using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Kitana.Infrastructure;
using Kitana.Service.Model;
using Kitana.Service.Services;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Kitana.Service.Services.ExternalServices;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Reflection.Emit;
using Kitana.Core.Logger;
using static System.Runtime.CompilerServices.RuntimeHelpers;

namespace Kitana.Service.Services
{
    public class OrganizationSettingsService
    {
        private readonly IDBOrgConfig _orgRepo;
        private readonly LogsService logsService;
        private readonly CyraxService _external;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly ISession _session;
        private readonly CloudWatchLogger _cwLogger;
        readonly string AppCode = Environment.GetEnvironmentVariable("Logging_AppCode");
        readonly string organizationObjectName = Environment.GetEnvironmentVariable("Kitana_Organization_ObjectName");


        public OrganizationSettingsService(IDBOrgConfig orgRepo, CyraxService external, LogsService logsService, IHttpContextAccessor accessor, CloudWatchLogger cloudWatchLogger)
        {
            httpContextAccessor = accessor;
            _session = httpContextAccessor.HttpContext.Session;
            this._orgRepo = orgRepo;
            _external = external;
            this.logsService = logsService;
            _cwLogger = cloudWatchLogger;
        }

        public async Task<IEnumerable<OrgConfigRS>> GetAllOrgConfigs()
        {
            try
            {
                IEnumerable<OrgConfig> config = await _orgRepo.GetAllOrgConfigsRepo();
                if (config == null)
                {
                    return Enumerable.Empty<OrgConfigRS>();
                }
                List<OrgConfigRS> result = new List<OrgConfigRS>();

                foreach (var orgData in config)
                {
                    var orgConfigs = JsonConvert.DeserializeObject<OrganizationConfigSettings>(orgData.OrgConfigs);
                    OrgConfigRS orgConfigRS = new OrgConfigRS
                    {
                        OrgConfigId = orgData.OrgConfigId,
                        OrgCode = orgData.OrgCode,
                        OrgConfigs = orgConfigs,
                        IsActive = orgData.IsActive,
                        CreatedAt = orgData.CreatedAt,
                        UpdatedAt = orgData.UpdatedAt
                    };

                    result.Add(orgConfigRS);
                }

                return result.AsEnumerable();
            }
            catch
            {
                throw;
            }
        }

        public async Task<OrgConfigRS> GetOrgConfigById(string code)
        {
            try
            {
                OrgConfig config = await _orgRepo.GetOrgConfigByIdRepo(code);
                var orgConfigs = JsonConvert.DeserializeObject<OrganizationConfigSettings>(config.OrgConfigs);
                OrgConfigRS orgConfigRS = new OrgConfigRS
                {
                    OrgConfigId = config.OrgConfigId,
                    OrgCode = config.OrgCode,
                    OrgConfigs = orgConfigs,
                    IsActive = config.IsActive,
                    CreatedAt = config.CreatedAt,
                    UpdatedAt = config.UpdatedAt
                };
                return orgConfigRS;
            }
            catch
            {
                throw;
            }
        }

        public async Task<OrgConfigRS> CreateOrgConfigService(string orgCode, string planType)
        {
            try
            {
                string cyrax_eventCode = Environment.GetEnvironmentVariable("Cyrax_OrgSettings_Create");
                string output = null;
                bool flag = true;
                var plan = await _orgRepo.fetchPlan(planType);
                if (plan == null)
                {
                    throw new ArgumentException("Plan Not Found");
                }
                var configuration = new OrgConfig
                {
                    OrgCode = orgCode,
                    OrgConfigs = plan,
                    IsActive = true
                };
                OrgConfig orgData = await _orgRepo.CreateOrgConfigRepo(configuration);
                if (orgData == null)
                {
                    throw new ArgumentException("OrgCode already exists!");
                }
                var orgConfigs = JsonConvert.DeserializeObject<OrganizationConfigSettings>(orgData.OrgConfigs);
                var config = new OrgConfigRS
                {
                    OrgConfigId = orgData.OrgConfigId,
                    OrgCode = orgData.OrgCode,
                    OrgConfigs = orgConfigs,
                    IsActive = orgData.IsActive,
                    CreatedAt = orgData.CreatedAt,
                    UpdatedAt = orgData.UpdatedAt
                };
                string insertEventCode = Environment.GetEnvironmentVariable("Kitana_OrgSettings_Insert");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Create_ActionType");

                LogsRQ updateLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = insertEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "PlanType", $"{planType}" }
                    },
                    ObjectName = organizationObjectName,
                    ObjectCode = config.OrgCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = new { config.OrgConfigId, config.OrgCode, config.OrgConfigs, config.CreatedAt }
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
                var mailCheck = await _external.SendEmailToOrganization(cyrax_eventCode, orgCode, JsonConvert.DeserializeObject<Plan>(plan));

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
                        return config;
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

        public async Task<OrgConfigRS> UpdateOrgConfig(OrgConfigRQ orgConfig)
        {
            try
            {
                string cyrax_eventCode = Environment.GetEnvironmentVariable("Cyrax_OrgSettings_Update");
                string output = null;
                bool flag = true;
                var plan = await _orgRepo.fetchPlan(orgConfig.planType);
                if (plan == null)
                {
                    throw new ArgumentException("Plan Not Found");
                }
                var existingOrgConfig = new OrgConfig
                {
                    OrgCode = orgConfig.OrgConfigCode,
                    OrgConfigs = plan,
                    IsActive = true
                };
                OrgConfig orgData = await _orgRepo.UpdateOrgConfigRepo(existingOrgConfig);
                if (orgData == null)
                {
                    throw new ArgumentException("OrgCode Not Found");
                }
                var orgConfigs = JsonConvert.DeserializeObject<OrganizationConfigSettings>(orgData.OrgConfigs);
                var config = new OrgConfigRS
                {
                    OrgConfigId = orgData.OrgConfigId,
                    OrgCode = orgData.OrgCode,
                    OrgConfigs = orgConfigs,
                    IsActive = orgData.IsActive,
                    CreatedAt = orgData.CreatedAt,
                    UpdatedAt = orgData.UpdatedAt
                };
                string updateEventCode = Environment.GetEnvironmentVariable("Kitana_OrgSettings_Update");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Update_ActionType");
                LogsRQ updateLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = updateEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "PlanType", $"{orgConfig.planType}" }
                    },
                    ObjectName = organizationObjectName,
                    ObjectCode = orgData.OrgCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    Channel = "Web",
                    LogData = new { config.OrgConfigId, config.OrgCode, config.OrgConfigs, config.UpdatedAt }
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
                var mailCheck = await _external.SendEmailToOrganization(cyrax_eventCode, orgConfig.OrgConfigCode, JsonConvert.DeserializeObject<Plan>(plan));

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
                        return config;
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

        public async Task<OrgConfig> DeleteOrgConfig(string orgCode)
        {
            try
            {
                string cyrax_eventCode = Environment.GetEnvironmentVariable("Cyrax_OrgSettings_Delete");
                string output = null;
                bool flag = true;
                var alreadyDelete = await _orgRepo.DeleteOrgConfigRepo(orgCode);
                if (alreadyDelete == null)
                {
                    throw new ArgumentException("OrgCode Not Found");
                }
                string deleteEventCode = Environment.GetEnvironmentVariable("Kitana_OrgSettings_Delete");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Delete_ActionType");
                LogsRQ updateLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = deleteEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "OrganizationSettings", $"{orgCode}" }
                    },
                    ObjectName = organizationObjectName,
                    ObjectCode = orgCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    Channel = "Web",
                    LogData = null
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
                var mailCheck = await _external.SendEmailToOrganizationDeletion(cyrax_eventCode, orgCode);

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
                        return alreadyDelete;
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

        public async Task<IEnumerable<Plan>> GetAllPlans()
        {
            try
            {
                IEnumerable<Plan> plans = await _orgRepo.GetAllPlanRepo();
                if (plans == null)
                {
                    return null;
                }
                return plans;
            }
            catch
            {
                throw;
            }
        }

        public async Task<Plan> CreatePlan(PlanRQ plan)
        {
            try
            {
                Plan planEntry = new Plan()
                {
                    Loglimit = plan.Loglimit,

                    RetentionPeriod = plan.RetentionPeriod,

                    PlanType = plan.PlanType
                };
                planEntry = await _orgRepo.CreatePlanRepo(planEntry);
                if (planEntry == null)
                {
                    return null;
                }
                return planEntry;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> ToggleOrgSettings(string orgCode, bool isActive)
        {
            try
            {
                return await _orgRepo.ToggleOrgSettings(orgCode, isActive);

            }
            catch
            {
                throw;
            }
        }
    }
}
