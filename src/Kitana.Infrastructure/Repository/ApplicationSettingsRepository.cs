using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Infrastructure.Repository
{
    public class ApplicationSettingsRepository : GenericRepository<AppConfig>, IDBAppConfig
    {
        private readonly KitanaDBContext _dbContext;

        public ApplicationSettingsRepository(KitanaDBContext DBcontext) : base(DBcontext)
        {
            this._dbContext = DBcontext;
        }

        public async Task<IEnumerable<AppConfig>> GetSettingsByOrgCode(string orgCode)
        {
            var orgId = await _dbContext.OrgConfigs.FirstOrDefaultAsync(x => x.OrgCode.Equals(orgCode) && x.IsActive == true);
            if (orgId == null)
            {
                throw new ArgumentException("OrgCode Not Found");
            }
            var configList = await _dbContext.AppConfigs.Where(app => app.OrgId.Equals(orgId.OrgConfigId) && app.IsActive == true).ToListAsync();

            return configList;
        }

        public async Task<AppConfig> GetSettingsById(string appCode)
        {
            AppConfig config = await _dbContext.AppConfigs.Where(app => app.AppCode.Equals(appCode) && app.IsActive == true).FirstOrDefaultAsync();
            if (config == null)
            {
                throw new ArgumentException("AppCode Not Found");
            }
            else
            {
                return config;
            }
        }

        public async Task<AppConfig> InsertAppSettings(AppConfig config)
        {
            try
            {
                _dbContext.Add(config);
                _dbContext.SetCreatedAtAndUpdatedAt(config);
                await _dbContext.SaveChangesAsync();
                return config;
            }
            catch (Exception)
            {
                throw new ArgumentException("AppCode already exists");
            }
        }
        public async Task<int> GetOrgId(string orgCode)
        {
            try
            {
                var id = await _dbContext.OrgConfigs.Where(org => org.OrgCode == orgCode && org.IsActive == true).Select(r => new { OrgConfigId = r.OrgConfigId }).FirstOrDefaultAsync();
                if (id == null)
                {
                    throw new ArgumentException("OrgCode Not Found");
                }
                int OrgId = id.OrgConfigId;
                return OrgId;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<bool> FetchEventById(int configId, string actionTitle)
        {
            var response = await _dbContext.Events.FirstOrDefaultAsync(e => e.AppConfigId == configId && e.ActionTitle.Equals(actionTitle));
            if (response != null)
            {
                return true;
            }
            return false;
        }



        public async Task<AppConfig> UpdateSetting(AppConfig setting)
        {
            _dbContext.Update(setting);
            _dbContext.SetCreatedAtAndUpdatedAt(setting);
            await _dbContext.SaveChangesAsync();
            return setting;
        }

        public async Task<string> DeleteSetting(string appCode)
        {
            using var transaction = _dbContext.Database.BeginTransaction();
            {
                try
                {
                    var setting = await _dbContext.AppConfigs.FirstOrDefaultAsync(s => s.AppCode.Equals(appCode) && s.IsActive == true);
                    setting.IsActive = false;
                    var orgCode = (await _dbContext.OrgConfigs.FirstOrDefaultAsync(s => s.OrgConfigId.Equals(setting.OrgId))).OrgCode;
                    var eventInAppCode = await _dbContext.Events.Where(s => s.AppConfigId.Equals(setting.AppConfigId) && s.IsActive).ToListAsync();
                    foreach (var eventCodeList in eventInAppCode)
                    {
                        await DeleteEventRepo(eventCodeList.EventCode);
                    }
                    _dbContext.Update(setting);
                    await _dbContext.SaveChangesAsync();
                    transaction.Commit();
                    return orgCode;
                }
                catch
                {
                    transaction.Rollback();
                    return null;
                }
            }
        }

        public async Task<string> DeleteEventRepo(string eventCode)
        {

            try
            {
                var toDelete = await _dbContext.Events.FirstOrDefaultAsync(ac => ac.EventCode.Equals(eventCode));
                if (toDelete == null)
                {
                    throw new ArgumentException("Event Not Found");
                }
                toDelete.IsActive = false;
                _dbContext.SetCreatedAtAndUpdatedAt(toDelete);
                await _dbContext.SaveChangesAsync();
                return eventCode;
            }

            catch
            {
                throw;
            }
        }

//Not needed
        public async Task<AppConfig> GetAppConfigById(int id)
        {
            try
            {
                var response = await _dbContext.AppConfigs.Where(a => a.AppConfigId == id).FirstOrDefaultAsync();
                if (response != null)
                {
                    return response;
                }
                return null;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<OrgConfig> GetOrgConfigByIdRepo(int orgId, string code)
        {
            var singleData = await _dbContext.OrgConfigs.FirstOrDefaultAsync(x => x.OrgConfigId == orgId && x.OrgCode.Equals(code) && x.IsActive == true);
            return singleData;
        }

        public async Task<List<string>> GetAllAppConfigs()
        {
            try
            {
                var appConfigs = await _dbContext.AppConfigs.Where(app => app.IsActive == true).ToListAsync();

                List<string> appCodeList = new List<string>();
                if (appConfigs == null)
                {
                    return null;
                }
                foreach (var item in appConfigs)
                {
                    appCodeList.Add(item.AppCode);
                }
                return appCodeList;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<bool> ToggleAppSettings(string appCode, bool isActive)
        {
            try
            {
                var appConfig = _dbContext.AppConfigs.Where(config => config.AppCode == appCode).FirstOrDefault();
                if (appConfig == null)
                {
                    throw new ArgumentException("AppCode Not Found");
                }
                await ToggleEvents(appConfig.AppConfigId, isActive);
                appConfig.IsActive = isActive;
                _dbContext.Update(appConfig);
                _dbContext.SetCreatedAtAndUpdatedAt(appConfig);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<bool> ToggleEvents(int appConfigId, bool isActive)
        {
            try
            {
                var eventList = _dbContext.Events.Where(x => x.AppConfigId.Equals(appConfigId)).ToList();
                foreach (var item in eventList)
                {
                    item.IsActive = isActive;
                    _dbContext.Update(item);
                    _dbContext.SetCreatedAtAndUpdatedAt(item);
                    await _dbContext.SaveChangesAsync();
                }
                return true;
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}
