using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class ApplicationSettingsRQ
    {
        [RegularExpression(@"^\d*[1-9]\d*$", ErrorMessage = "Invalid Retention period value")]
        public int RetentionPeriod { get; set; }

        [RegularExpression(@"^\d*[1-9]\d*$", ErrorMessage = "Invalid Pagination configuration value")]
        public int PaginationConfiguration { get; set; }

    }
}
