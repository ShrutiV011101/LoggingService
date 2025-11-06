using Amazon.Runtime.Internal.Util;
using Azure;
using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Kitana.Infrastructure;
using Kitana.Infrastructure.Repository;
using Kitana.Service.Model;
using Kitana.Service.Model.ResponseHandlers;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Services
{
    public class EventsService
    {
        private readonly IDBEvents _eventsRepository;
        private readonly ILogger<EventsService> _logger;
        private readonly LogsService _logsService;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly ISession _session;
        readonly string eventObjectName = Environment.GetEnvironmentVariable("Kitana_Event_ObjectName");
        readonly string AppCode = Environment.GetEnvironmentVariable("Logging_AppCode");


        public EventsService(IDBEvents eventsRepository, ILogger<EventsService> logger, IHttpContextAccessor accessor, LogsService logsService)
        {
            httpContextAccessor = accessor;
            _session = httpContextAccessor.HttpContext.Session;
            _eventsRepository = eventsRepository;
            _logger = logger;
            _logsService = logsService;
        }


        public async Task<List<EventsRS>> InsertEventAsync(string appCode, EventsRQ eventModel)
        {
            try
            {
                List<EventsRS> finalResponse = new();
                var appId = await _eventsRepository.GetAppConfig(appCode);
                if(appId == 0){
                    throw new ArgumentException("AppCode Not Found");
                }
                if (!await _eventsRepository.CheckEventCode(eventModel.EventCode))
                {
                    throw new ArgumentException("EventCode already exists");
                }
                foreach (var item in eventModel.TargetType)
                {
                    Event newEvent = new()
                    {
                        AppConfigId = appId,
                        EventCode = eventModel.EventCode,
                        ActionTitle = eventModel.ActionTitle,
                        TargetType = item
                    };
                  
                    Event response = await _eventsRepository.InsertOneAsync(newEvent);
                    EventsRS currentEvent = new()
                    {
                        Id = response.EventId,
                        AppConfigId = appId,
                        EventCode = response.EventCode,
                        ActionTitle = response.ActionTitle,
                        TargetType = response.TargetType,
                        CreatedAt = response.CreatedAt,
                        UpdatedAt = response.UpdatedAt
                    };
                    finalResponse.Add(currentEvent);
                }
                string insertEventCode = Environment.GetEnvironmentVariable("Kitana_Event_Insert");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Create_ActionType");

                var orgCode = await _eventsRepository.GetOrgCode(appCode);

                LogsRQ deleteLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = insertEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "appCode", $"{appCode}" },
                        { "orgCode",$"{orgCode}" }
                    },
                    ObjectName = eventObjectName,
                    ObjectCode = appCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = finalResponse

                };
                if (await _logsService.InsertLogs(AppCode, deleteLogsRequest) == null)
                {
                    throw new InvalidOperationException("Unable to log this entry in Kitana");
                }
                return finalResponse;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "An error occurred during event insertion");
                throw;
            }
        }


        public async Task<List<EventsRS>> GetEventsByCriteriaAsync(string appCode, string actionTitle)
        {
            try
            {
                var configId = await _eventsRepository.GetAppConfig(appCode);
                if (configId == 0)
                {
                    throw new ArgumentException("AppCode Not Found");
                }
                var res = await _eventsRepository.GetEventsByCriteria(configId, actionTitle);

                var ret = res.Select(e => new EventsRS
                {
                    Id = e.EventId,
                    AppConfigId = e.AppConfigId,
                    ActionTitle = e.ActionTitle,
                    TargetType = e.TargetType,
                    EventCode = e.EventCode,
                    CreatedAt = e.CreatedAt,
                    UpdatedAt = e.UpdatedAt
                }).ToList();
                return ret;
            }catch{
                throw;
            }
        }
        public async Task<bool> DeleteEventAsync(string appCode, string eventCode)
        {

            try
            {
                await _eventsRepository.CheckAppCode(appCode, eventCode);
                var deletedEventCode =  await _eventsRepository.DeleteEventRepo(eventCode);
                string delEventCode = Environment.GetEnvironmentVariable("Kitana_Event_Delete");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Delete_ActionType");
                var orgCode = await _eventsRepository.GetOrgCode(appCode);

                LogsRQ deleteLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = delEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "appCode", $"{appCode}" },
                        { "orgCode",$"{orgCode}" }
                    },
                    ObjectName = eventObjectName,
                    ObjectCode = deletedEventCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = null

                };
                if (await _logsService.InsertLogs(AppCode, deleteLogsRequest) == null)
                {
                    throw new InvalidOperationException("Unable to log this entry in Kitana");
                }
                return true;
            }
            catch
            {
                _logger.LogError("An unexpected error occurred during event deletion");
                throw;
            }
            

        }

        public async Task<List<EventsRS>> UpdateEventAsync(string appCode, string eventCode, EventsUpdateRQ eventModel, bool isActive)
        {
            try
            {
                List<EventsRS> finalResponse = new();
                List<Event> responses = new();

                bool checkActive = await _eventsRepository.CheckAppCode(appCode, eventCode);
                if (checkActive != isActive)
                {
                    responses = await _eventsRepository.IsActiveToggle(eventCode, isActive);
                }
                else
                {
                    if (eventModel.ActionTitle == null && eventModel.TargetType != null)
                    {
                        responses = await _eventsRepository.UpdateTargetTypeRepoAsync(eventCode, eventModel.TargetType);
                    }
                    else if (eventModel.TargetType == null && eventModel.ActionTitle != null)
                    {
                        responses = await _eventsRepository.UpdateActionTitleRepoAsync(eventCode, eventModel.ActionTitle);
                    }
                    else if (eventModel.TargetType != null && eventModel.ActionTitle != null)
                    {
                        responses = await _eventsRepository.UpdateActionTitleRepoAsync(eventCode, eventModel.ActionTitle);
                        responses = await _eventsRepository.UpdateTargetTypeRepoAsync(eventCode, eventModel.TargetType);
                    }
                    else
                    {
                        return null;
                    }
                    if (responses == null)
                    {
                        _logger.LogError("An error occurred while inserting the events");
                        throw new Exception("An error occurred while updating the events");
                    }
                }
                foreach (var response in responses)
                {
                    EventsRS currentEvent = new()
                    {
                        Id = response.EventId,
                        AppConfigId = response.AppConfigId,
                        EventCode = response.EventCode,
                        ActionTitle = response.ActionTitle,
                        TargetType = response.TargetType,
                        CreatedAt = response.CreatedAt,
                        UpdatedAt = response.UpdatedAt
                    };
                    finalResponse.Add(currentEvent);
                }
                string updateEventCode = Environment.GetEnvironmentVariable("Kitana_Event_Update");
                string actionType = Environment.GetEnvironmentVariable("Kitana_Update_ActionType");

                var orgCode = await _eventsRepository.GetOrgCode(appCode);

                LogsRQ deleteLogsRequest = new()
                {
                    ExecutedOn = DateTime.Now,
                    EventCode = updateEventCode,
                    Targets = new Dictionary<string, string>
                    {
                        { "appCode", $"{appCode}" },
                        { "orgCode",$"{orgCode}" }
                    },
                    ObjectName = eventObjectName,
                    ObjectCode = appCode,
                    ActionType = actionType,
                    ExecutedBy = _session.GetString("Email"),
                    LogData = finalResponse
                };
                if (await _logsService.InsertLogs(AppCode, deleteLogsRequest) == null)
                {
                    throw new InvalidOperationException("Unable to log this entry in Kitana");
                }
                return finalResponse;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "An error occurred during event updation");
                throw;
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "An unidentified error occurred during event updation");
                throw;
            }
        }
    }
}
