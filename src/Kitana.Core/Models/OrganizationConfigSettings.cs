using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Models
{
    public class OrganizationConfigSettings
    {
        public int? LogLimit { get; set; }
        public int RetentionPeriod { get; set; }
        public string PlanType { get; set; }
    }
}
