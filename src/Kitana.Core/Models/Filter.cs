using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Models
{
    public class FilterCriteria
    {
        public string Field { get; set; }
        public string Value { get; set; }
        public string Condition { get; set; }
    }

    public class Filter
    {
        public string ObjectType { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public List<FilterCriteria> Filters { get; set; }
    }
}
