using Kitana.Core.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class OrgConfigRQ
    {
        [Required]
        public string OrgConfigCode { get; set; }

        [Required]
        public string planType { get; set; }
    }
}
