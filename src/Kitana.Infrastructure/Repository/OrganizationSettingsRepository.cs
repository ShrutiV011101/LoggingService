using Amazon.Auth.AccessControlPolicy;
using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Interfaces;
using Kitana.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
namespace Kitana.Infrastructure.Repository
{
    public class OrganizationSettingsRepository : GenericRepository<OrgConfig>, IDBOrgConfig
    {
        private readonly KitanaDBContext _context;
        private readonly ApplicationSettingsRepository applicationSettingsRepository;
        public OrganizationSettingsRepository(KitanaDBContext context, ApplicationSettingsRepository applicationSettingsRepository) : base(context)
        {
            _context = context;
            this.applicationSettingsRepository = applicationSettingsRepository;
        }

        public async Task<IEnumerable<OrgConfig>> GetAllOrgConfigsRepo()
        {
            return await _context.OrgConfigs.Where(x => x.IsActive == true).ToListAsync();
        }
        public async Task<OrgConfig> GetOrgConfigByIdRepo(string code)
        {
            var singleData = await _context.OrgConfigs.FirstOrDefaultAsync(x => x.OrgCode == code && x.IsActive == true);
            if (singleData == null)
            {
                throw new ArgumentException("OrgCode Not Found");
            }
            return singleData;
        }
        public async Task<OrgConfig> CreateOrgConfigRepo(OrgConfig orgConfig)
        {
            var check = await _context.OrgConfigs.FirstOrDefaultAsync(x => x.OrgCode == orgConfig.OrgCode && x.IsActive == true);
            if (check != null)
            {
                return null;
            }
            _context.OrgConfigs.Add(orgConfig);
            orgConfig = _context.SetCreatedAtAndUpdatedAt(orgConfig);
            _context.SaveChanges();
            return orgConfig;
        }

        public async Task<OrgConfig> UpdateOrgConfigRepo(OrgConfig orgConfig)

        {
            var existingConfig = await _context.OrgConfigs.FirstOrDefaultAsync(x => x.OrgCode == orgConfig.OrgCode && x.IsActive == true);
            if (existingConfig == null)
            {
                return null;
            }
            existingConfig.OrgConfigs = orgConfig.OrgConfigs;
            existingConfig.IsActive = true;
            existingConfig = _context.SetCreatedAtAndUpdatedAt(existingConfig);
            _context.SaveChanges();

            return existingConfig;
        }

        public async Task<OrgConfig> DeleteOrgConfigRepo(String code)
        {
            var orgConfigToDelete = await _context.OrgConfigs.FirstOrDefaultAsync(x => x.OrgCode.Equals(code) && x.IsActive == true);
            if (orgConfigToDelete != null)
            {
                var orgId = orgConfigToDelete.OrgConfigId;
                var appConfigs = _context.AppConfigs.Where(o => o.OrgId == orgId).ToList();
                foreach (var appConfig in appConfigs)
                {
                    await applicationSettingsRepository.DeleteSetting(appConfig.AppCode);
                }
                orgConfigToDelete.IsActive = false;
                _context.SaveChanges();

                return orgConfigToDelete;
            }
            else
            {
                return null;
            }
        }

        public async Task<IEnumerable<Plan>> GetAllPlanRepo()
        {
            return await _context.Plans.ToListAsync();
        }
        public async Task<Plan> CreatePlanRepo(Plan plan)
        {
            var check = await _context.Plans.FirstOrDefaultAsync(x => (x.PlanType.Equals(plan.PlanType)) || (x.RetentionPeriod == plan.RetentionPeriod && x.Loglimit == plan.Loglimit));
            if (check != null)
            {
                throw new ArgumentException("Plan Already Exists");
            }
            _context.Plans.Add(plan);
            _context.SaveChanges();
            return plan;
        }

        public async Task<string> fetchPlan(string planType)
        {
            var plan = await _context.Plans.FirstOrDefaultAsync(x => x.PlanType.Equals(planType));
            if (plan == null)
            {
                return null;
            }
            var setting = JsonConvert.SerializeObject(plan);
            return setting;
        }

        public async Task<bool> ToggleOrgSettings(string orgCode, bool isActive)
        {
            try
            {
                var orgConfig = _context.OrgConfigs.Where(x => x.OrgCode.Equals(orgCode)).FirstOrDefault();
                if (orgConfig == null)
                {
                    throw new ArgumentException("OrgCode Not Found");
                }
                var appList = _context.AppConfigs.Where(x => x.OrgId.Equals(orgConfig.OrgConfigId)).ToList();
                foreach (var item in appList)
                {
                    await applicationSettingsRepository.ToggleAppSettings(item.AppCode, isActive);
                }
                orgConfig.IsActive = isActive;
                _context.Update(orgConfig);
                _context.SetCreatedAtAndUpdatedAt(orgConfig);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}