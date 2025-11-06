using Kitana.Api.KitanaCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Interfaces
{
    public interface IDBOrgConfig : IDBGenericRepository<OrgConfig>
    {
        public Task<OrgConfig> GetOrgConfigByIdRepo(string code);
        public Task<IEnumerable<OrgConfig>> GetAllOrgConfigsRepo();
        public Task<IEnumerable<Plan>> GetAllPlanRepo();
        public Task<Plan> CreatePlanRepo(Plan plan);
        public Task<OrgConfig> CreateOrgConfigRepo(OrgConfig orgConfig);
        public Task<OrgConfig> UpdateOrgConfigRepo( OrgConfig orgConfig);
        public Task<OrgConfig> DeleteOrgConfigRepo(string code);
        public Task<string> fetchPlan(string planType);
        public Task<bool> ToggleOrgSettings(string orgCode, bool isActive);
    }
}
