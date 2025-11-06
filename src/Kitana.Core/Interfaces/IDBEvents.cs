using Kitana.Api.KitanaCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Interfaces
{
    public  interface IDBEvents : IDBGenericRepository<Event>
    {
        public Task<bool> CheckEventCode(string code);
        public Task<Event> InsertOneAsync(Event eventModel);
        public Task<List<Event>> GetEventsByCriteria(int appId, string actiontitle);
        public Task<int> GetAppConfig(string appCode);
        public bool NoDuplicate(Event eventModel);
        public Task<string> DeleteEventRepo(string eventCode);
        public Task<List<Event>> UpdateTargetTypeRepoAsync(string eventCode, List<string> targetTypes);
        public Task<List<Event>> UpdateActionTitleRepoAsync(string eventCode, string actionTitle);
        public Task<bool> CheckAppCode(string appCode, string eventCode);
        public Task<List<Event>> IsActiveToggle(string eventCode, bool isActive);
        public Task<string> GetOrgCode(string appId);

    }
}
