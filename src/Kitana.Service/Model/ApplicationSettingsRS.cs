using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class ApplicationSettingsRS
    {
        public int AppConfigId { get; set; }

        public string AppCode { get; set; }

        public ApplicationConfigSettings AppConfigs { get; set; }

        public List<Event> Events { get; set; }

        public bool? IsActive { get; set; }

        public int? OrgId { get; set; }
       
    }
}
