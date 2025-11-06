using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class PlanRQ
    {
        [Required]
        public int Loglimit { get; set; }
        [Required]
        public int RetentionPeriod { get; set; }
        [Required]
        public string PlanType { get; set; }
    }
}
