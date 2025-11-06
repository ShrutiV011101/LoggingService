using Azure.Core;
using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Kitana.Infrastructure;
using Kitana.Infrastructure.Repository;
using Kitana.Service.Model;
using Microsoft.Extensions.Configuration;
using Kitana.Service.Services.ExternalServices;
using Newtonsoft.Json;
using SharpCompress.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Kitana.Core.Logger;
using Microsoft.Data.SqlClient;

namespace Kitana.Service.Services
{
    public class ApplicationSettingsService
    {
        private readonly IDBAppConfig repository;
        private readonly IDBOrgConfig orgRepository;
        private readonly EventsRepository eventsRepository;
        private readonly IDBLogs logRepo;
        private readonly LogsService logsService;
        private readonly CyraxService _external;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly ISession _session;
        private readonly CloudWatchLogger _cwLogger;
        readonly string applicationObjectName = Environment.GetEnvironmentVariable("Kitana_Organization_ObjectName");
        readonly string AppCode = Environment.GetEnvironmentVariable("Logging_AppCode");

        public ApplicationSettingsService(IDBOrgConfig orgRepository, EventsRepository eventsRepository, IDBAppConfig repo, IDBLogs logRepo, LogsService logsService, CyraxService external, IHttpContextAccessor accessor, CloudWatchLogger cloudWatchLogger)
        {
            httpContextAccessor = accessor;
            _session = httpContextAccessor.HttpContext.Session;
            repository = repo;
            this.orgRepository = orgRepository;
            this.eventsRepository = eventsRepository;
            this.logRepo = logRepo;
            this.logsService = logsService;
            _external = external;
            this.logsService = logsService;
            _cwLogger = cloudWatchLogger;
        }

        public async Task<IEnumerable<ApplicationSettingsRS>> GetSettingsByOrgCode(string orgCode)
        {
            try
            {
                var settingsList = await repository.GetSettingsByOrgCode(orgCode);

                var responseList = new List<ApplicationSettingsRS>();
                foreach (var settings in settingsList)
                {
                    ApplicationConfigSettings config = JsonConvert.DeserializeObject<ApplicationConfigSettings>(settings.AppConfigs);
                    List<Event> events = await eventsRepository.GetEventsByCriteria(settings.AppConfigId, null);

                    var response = new ApplicationSettingsRS()
                    {
                        AppConfigId = settings.AppConfigId,
                        AppCode = settings.AppCode,
                        AppConfigs = config,
                        Events = events,
                        IsActive = settings.IsActive,
                        OrgId = settings.OrgId
                    };

                    responseList.Add(response);
                }

                return responseList;
            }
            catch
            {
                throw;
            }
        }

        public async Task<ApplicationSettingsRS> GetSettingsById(string appCode)
        {
            try
            {
                var settings = await repository.GetSettingsById(appCode);
                ApplicationConfigSettings config = JsonConvert.DeserializeObject<ApplicationConfigSettings>(settings.AppConfigs);
                List<Event> events = await eventsRepository.GetEventsByCriteria(settings.AppConfigId, null);

                ApplicationSettingsRS response = new ApplicationSettingsRS()
                {
                    AppConfigId = settings.AppConfigId,
                    AppCode = settings.AppCode,
                    AppConfigs = config,
                    Events = events,
                    IsActive = settings.IsActive,
                    OrgId = settings.OrgId
                };
                return response;
            }
            catch
            {
                throw;
            }
        }

        public async Task<AppSettingsRS> InsertAppSettings(ApplicationSettingsRQ request, string appCode, string orgCode)
        {
            try
            {
                string cyrax_eventCode = Environment.GetEnvironmentVariable("Cyrax_AppSettings_Create");
                string output = null;
                bool flag = true;
                OrgConfig orgConfig = await orgRepository.GetOrgConfigByIdRepo(orgCode);
                OrganizationConfigSettings orgSettings = JsonConvert.DeserializeObject<OrganizationConfigSettings>(orgConfig.OrgConfigs);

                if (request.RetentionPeriod > orgSettings.RetentionPeriod)
                {
                    throw new ArgumentException("Invalid value for retention period");
                }

                ApplicationConfigSettings settings = new()
                {
                    RetentionPeriod = request.RetentionPeriod,
                    PaginationConfiguration = request.PaginationConfiguration
                };
                var AppConfigJson = JsonConvert.SerializeObject(settings);
                AppConfig config = new()
                {
                    AppCode = appCode,
                    AppConfigs = AppConfigJson,
                    IsActive = true,
                    OrgId = await repository.GetOrgId(orgCode),
                };
                config = await repository.InsertAppSettings(config);
                await logRepo.LogTTL(appCode);
                string eventCode = Environment.GetEnvironmentVariable("Kitana_AppSettings_Insert");
string actionType = Environment.GetEnvironmentVariable("Kitana_Create_ActionType");
                LogsRQ logsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = eventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "ApplicationSettings", $"{orgCode}" }
                    },
                    ObjectName = applicationObjectName,
                    ObjectCode = appCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = new { config.AppConfigId, config.AppCode, config.AppConfigs, config.OrgId, config.CreatedAt },
                };

                if (await logsService.InsertLogs(AppCode, logsRequest) == null)
                {
                    output = "Could not log data and ";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    flag = false;
                }
                else
                {
                    output = "Kitana has logged this entry and ";
                }

                var mailCheck = await _external.SendEmailToApplication(cyrax_eventCode, orgCode, appCode, request.RetentionPeriod, request.PaginationConfiguration);

                if (mailCheck == null)
                {
                    output = output + "Could not send mail";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    throw new InvalidOperationException(output);
                }
                else
                {
                    output = output + "Mail sent successfully";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    if (flag)
                    {
                        return new AppSettingsRS
                        {
                            AppConfigId = config.AppConfigId,
                            AppCode = config.AppCode,
                            AppConfigs = JsonConvert.DeserializeObject<ApplicationConfigSettings>(config.AppConfigs),
                            OrgId = config.OrgId
                        };
                    }
                    else
                    {
                        throw new InvalidOperationException(output);
                    }
                }
            }
            catch
            {
                throw;
            }
        }

        public async Task<AppSettingsRS> UpdateSettingAsync(string appCode, AppSettingsRQ request, string orgCode)
        {
            try
            {
                string cyrax_eventCode = Environment.GetEnvironmentVariable("Cyrax_AppSettings_Update");
                string output = null;
                bool flag = true;
                var existingSetting = await repository.GetSettingsById(appCode);

                OrgConfig orgConfig = await repository.GetOrgConfigByIdRepo(existingSetting.OrgId, orgCode);
                if (orgConfig == null)
                {
                    throw new ArgumentException("OrgCode Not Found");
                }
                OrganizationConfigSettings orgSettings = JsonConvert.DeserializeObject<OrganizationConfigSettings>(orgConfig.OrgConfigs);

                if (request.RetentionPeriod > orgSettings.RetentionPeriod)
                {
                    throw new ArgumentException("Invalid value for retention period");

                }
                var existingAppConfigs = JsonConvert.DeserializeObject<ApplicationConfigSettings>(existingSetting.AppConfigs);
                existingAppConfigs.RetentionPeriod = request.RetentionPeriod;
                existingAppConfigs.PaginationConfiguration = request.PaginationConfiguration;
                existingSetting.AppConfigs = JsonConvert.SerializeObject(existingAppConfigs);

                existingSetting = await repository.UpdateSetting(existingSetting);
                await logRepo.LogTTL(appCode);
                string updateEventCode = Environment.GetEnvironmentVariable("Kitana_AppSettings_Update");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Update_ActionType");
                var config = existingSetting;
                LogsRQ updateLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = updateEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "ApplicationSettings", $"{orgCode}" }
                    },
                    ObjectName = applicationObjectName,
                    ObjectCode = config.AppCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = new { config.AppConfigId, config.AppCode, existingAppConfigs, config.OrgId, config.UpdatedAt },
                };

                if (await logsService.InsertLogs(AppCode, updateLogsRequest) == null)
                {
                    output = "Could not log data and ";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    flag = false;
                }
                else
                {
                    output = "Kitana has logged this entry and ";
                }
                await logRepo.LogTTL(appCode);
                var mailCheck = await _external.SendEmailToApplication(cyrax_eventCode, orgCode, appCode, request.RetentionPeriod, request.PaginationConfiguration);
                if (mailCheck == null)
                {
                    output = output + "Could not send mail";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    throw new InvalidOperationException(output);
                }
                else
                {
                    output = output + "Mail sent successfully";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    if (flag)
                    {
                        return new AppSettingsRS
                        {
                            AppConfigId = existingSetting.AppConfigId,
                            AppCode = existingSetting.AppCode,
                            AppConfigs = existingAppConfigs,
                            OrgId = existingSetting.OrgId
                        };
                    }
                    else
                    {
                        throw new InvalidOperationException(output);
                    }
                }
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> DeleteSettingAsync(string appCode)
        {
            try
            {
                string cyrax_eventCode = Environment.GetEnvironmentVariable("Cyrax_AppSettings_Delete");
                string output = null;
                bool flag = true;
                var existingSetting = await repository.GetSettingsById(appCode);
                if (existingSetting == null)
                {
                    return false;
                }
                string deleteEventCode = Environment.GetEnvironmentVariable("Kitana_AppSettings_Delete");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Delete_ActionType");
                LogsRQ deleteLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = deleteEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "ApplicationSettings", $"{appCode}" }
                    },
                    ObjectName = applicationObjectName,
                    ObjectCode = appCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = null

                };
                string orgCode = await repository.DeleteSetting(appCode);
                if(orgCode == null){
                    throw new Exception("Could not delete application settings");
                }
                if (await logsService.InsertLogs(AppCode, deleteLogsRequest) == null)
                {
                    output = "Could not log data and ";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    flag = false;
                }
                else
                {
                    output = "Kitana has logged this entry and ";
                }
                var mailCheck = await _external.SendEmailToApplicationDeletion(cyrax_eventCode, orgCode, appCode);
                if (mailCheck == null)
                {
                    output = output + "Could not send mail";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    throw new InvalidOperationException(output);
                }
                else
                {
                    output = output + "Mail sent successfully";
                    await _cwLogger.log($"Error while inserting logs: {output}", null);
                    if (flag)
                    {
                        return true;
                    }
                    else
                    {
                        throw new InvalidOperationException(output);
                    }
                }
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> ToggleAppSettings(string appCode, bool isActive)
        {
            try
            {
                return await repository.ToggleAppSettings(appCode, isActive);
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}