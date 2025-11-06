using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Service.Model
{
    public class LogsVersionRS
    {
        public string EventCode { get; set; }

        public string ObjectName { get; set; }

        public string ObjectCode { get; set; }

        public string ActionType { get; set; }

        public object CurrentVersion { get; set; }

        public object PreviousVersion { get; set; }
    }
}
