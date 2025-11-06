using Amazon.CloudWatchLogs.Model.Internal.MarshallTransformations;
using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using MongoDB.Driver.Core.Operations;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Net;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Kitana.Infrastructure.Repository
{
    public class EventsRepository : GenericRepository<Event>, IDBEvents
    {
        private readonly KitanaDBContext _context;

        public EventsRepository(KitanaDBContext context) : base(context)
        {
            _context = context;
        }

        public async Task<bool> CheckEventCode(string code)
        {
            var check = await _context.Events.FirstOrDefaultAsync(x => x.EventCode.Equals(code));
            if (check != null)
            {
                return false;
            }
            return true;
        }

        public async Task<Event> InsertOneAsync(Event eventModel)
        {
            try
            {
                if (NoDuplicate(eventModel))
                {
                    _context.Add(eventModel);
                    eventModel = _context.SetCreatedAtAndUpdatedAt(eventModel);
                    await _context.SaveChangesAsync();
                    return eventModel;
                }
                else
                {
                    throw new ArgumentException("Event Already Exists");
                }
            }
            catch
            {
                throw;
            }
        }

        public async Task<List<Event>> GetEventsByCriteria(int appId, string actiontitle)
        {
            List<Event> eventList;
            if (actiontitle == null)
            {
                eventList = await _context.Events.Where(e => e.AppConfigId == appId && e.IsActive).ToListAsync();
            }
            else
            {
                eventList = await _context.Events.Where(e => e.AppConfigId == appId && e.ActionTitle.Equals(actiontitle) && e.IsActive).ToListAsync();
            }
            return eventList;
        }

        public bool NoDuplicate(Event eventModel)
        {
            var trueEventCode = _context.Events.FirstOrDefault(ac => ac.EventCode.Equals(eventModel.EventCode));
            if (trueEventCode != null)
            {
                var trueActionTitle = _context.Events.FirstOrDefault(ac => ac.ActionTitle.Equals(eventModel.ActionTitle));
                if (trueActionTitle != null)
                {
                    var trueTargetType = _context.Events.FirstOrDefault(ac => ac.TargetType.Equals(eventModel.TargetType) && ac.EventCode.Equals(eventModel.EventCode));
                    if (trueTargetType != null)
                    {
                        return false;
                    }
                    else
                        return true;
                }
                else
                {
                    return true;
                }
            }
            else return true;
        }

        public async Task<int> GetAppConfig(string appCode)
        {
            var appConfig = await _context.AppConfigs.FirstOrDefaultAsync(ac => ac.AppCode.Equals(appCode) && ac.IsActive == true);

            if (appConfig == null)
            {
                return 0;
            }
            return appConfig.AppConfigId;
        }

        public async Task<string> DeleteEventRepo(string eventCode)
        {
            try
            {
                var toDelete = await _context.Events.Where(ac => ac.EventCode.Equals(eventCode)).ToListAsync();
                if (toDelete == null)
                {
                    throw new ArgumentException("Event Not Found");
                }
                foreach (var item in toDelete)
                {
                    item.IsActive = false;
                    _context.SetCreatedAtAndUpdatedAt(item);
                    await _context.SaveChangesAsync();
                }
                return eventCode;
            }

            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Event>> UpdateTargetTypeRepoAsync(string eventCode, List<string> targetTypes)
        {
            // Filter out duplicates from targetTypes
            var uniqueTargetTypes = new HashSet<string>(targetTypes);

            var toUpdate = await _context.Events.Where(x => x.EventCode.Equals(eventCode) && x.IsActive).ToListAsync();
            if (toUpdate.Count == 0)
            {
                throw new ArgumentException("Event Not Found");
            }

            // Update existing targetTypes
            for (int i = 0; i < Math.Min(toUpdate.Count, uniqueTargetTypes.Count); i++)
            {
                toUpdate[i].TargetType = uniqueTargetTypes.ElementAt(i);
                _context.SetCreatedAtAndUpdatedAt(toUpdate[i]);
            }
            await _context.SaveChangesAsync();


            // Remove extra targetTypes if any
            if (toUpdate.Count > uniqueTargetTypes.Count)
            {
                var extraToUpdate = toUpdate.Skip(uniqueTargetTypes.Count).ToList();
                _context.Events.RemoveRange(extraToUpdate);
                foreach (var extraEvent in extraToUpdate)
                {
                    toUpdate.Remove(extraEvent);
                }
                await _context.SaveChangesAsync();
            }
            else if (uniqueTargetTypes.Count > toUpdate.Count)
            {
                // Create and add new targetTypes
                var newTargetTypes = uniqueTargetTypes.Skip(toUpdate.Count);
                foreach (var newTargetType in newTargetTypes)
                {
                    var newEvent = new Event
                    {
                        EventCode = eventCode,
                        TargetType = newTargetType,
                        AppConfigId = toUpdate[0].AppConfigId,
                        ActionTitle = toUpdate[0].ActionTitle
                    };
                    _context.Events.Add(newEvent);
                    toUpdate.Add(newEvent);
                    _context.SetCreatedAtAndUpdatedAt(newEvent);
                }
                await _context.SaveChangesAsync();
            }
            return toUpdate;
        }

        public async Task<List<Event>> UpdateActionTitleRepoAsync(string eventCode, string actionTitle)
        {
            var toUpdate = await _context.Events.Where(x => x.EventCode.Equals(eventCode) && x.IsActive).ToListAsync();
            foreach (var item in toUpdate)
            {
                item.ActionTitle = actionTitle;
                _context.SetCreatedAtAndUpdatedAt(item);
            }
            await _context.SaveChangesAsync();
            return toUpdate;
        }

        public async Task<bool> CheckAppCode(string appCode, string eventCode)
        {
            var appconfig = await _context.AppConfigs.FirstOrDefaultAsync(x => x.AppCode.Equals(appCode) && x.IsActive == true);
            if (appconfig == null)
            {
                throw new ArgumentException("AppCode Not Found");
            }
            var appId = appconfig.AppConfigId;
            var rightApp = await _context.Events.FirstOrDefaultAsync(x => x.AppConfigId.Equals(appId) && x.EventCode.Equals(eventCode));
            if (rightApp == null)
            {
                throw new ArgumentException("Event Not Found");
            }
            return rightApp.IsActive;
        }
        public async Task<List<Event>> IsActiveToggle(string eventCode, bool isActive)
        {
            var deletedEvent = await _context.Events.Where(x => x.EventCode.Equals(eventCode)).ToListAsync();
            if (deletedEvent.Count == 0)
            {
                throw new ArgumentException("Event Not Found");
            }
            foreach (var item in deletedEvent)
            {
                item.IsActive = isActive;
                _context.SetCreatedAtAndUpdatedAt(item);
            }
            await _context.SaveChangesAsync();
            return deletedEvent;
        }

        public async Task<string> GetOrgCode(string appCode)
        {
            var appconfig = await _context.AppConfigs.FirstOrDefaultAsync(x => x.AppCode.Equals(appCode));
            if (appconfig == null)
            {
                throw new ArgumentException("AppCode Not Found");
            }
            var orgConfig = await _context.OrgConfigs.FirstOrDefaultAsync(x => x.OrgConfigId.Equals(appconfig.OrgId));
            if (orgConfig == null)
            {
                throw new ArgumentException("OrgCode Not Found");
            }
            return orgConfig.OrgCode;
        }
    }
}