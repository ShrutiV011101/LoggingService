using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kitana.Core.Models;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace Kitana.Service.Model
{
    public class LogsRQ
    {
        
        [Required]
        public string EventCode { get; set; }

        [Required]
        public string ObjectName { get; set; }

        [BsonRequired]
        public string ObjectCode { get; set; }

        [Required]
        public string ActionType { get; set; }

        [Required]
        public Dictionary<string, string> Targets { get; set; }

        [Required]
        public string ExecutedBy { get; set; }

        [Required]
        public DateTime ExecutedOn { get; set; }

        public string Channel { get; set; }

        public string ServerName { get; set; }

        public string ServerIpAddress { get; set; }

        public object LogData { get; set; }


    }
}


