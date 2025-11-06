using Kitana.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class OrgConfigRS
    {
        public int OrgConfigId { get; set; }

        public string OrgCode { get; set; }

        public OrganizationConfigSettings OrgConfigs { get; set; }

        public bool? IsActive { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
