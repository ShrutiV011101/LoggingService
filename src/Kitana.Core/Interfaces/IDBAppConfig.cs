using Kitana.Api.KitanaCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Interfaces
{
    public interface IDBAppConfig : IDBGenericRepository<AppConfig>
    {
        public Task<IEnumerable<AppConfig>> GetSettingsByOrgCode(string orgCode);
        public Task<AppConfig> GetSettingsById(string appCode);
        public Task<AppConfig> InsertAppSettings(AppConfig config);
        public Task<int> GetOrgId(string orgCode);
        public Task<bool> FetchEventById(int configId, string actionTitle);
        public Task<AppConfig> GetAppConfigById(int id);
        public Task<string> DeleteSetting(string appCode);
        public Task<AppConfig> UpdateSetting(AppConfig setting);
        public Task<OrgConfig> GetOrgConfigByIdRepo(int orgId, string code);
        public Task<List<string>> GetAllAppConfigs();
        public Task<bool> ToggleAppSettings(string appCode, bool isActive);
    }
}
