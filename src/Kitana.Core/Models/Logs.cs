using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Core.Models
{
    public class Logs
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonElement("eventCode")]
        public string EventCode { get; set; }

        [BsonElement("objectName")]
        public string ObjectName { get; set; }

        [BsonElement("objectCode")]
        public string ObjectCode { get; set; }

        [BsonElement("actionType")]
        public string ActionType { get; set; }

        [BsonElement("targets")]
        public Dictionary<string, string> Targets { get; set; }

        [BsonElement("executedOn")]
        public DateTime ExecutedOn { get; set; }

        [BsonElement("executedBy")]
        public string ExecutedBy { get; set; }

        [BsonElement("channel")]
        public string Channel { get; set; }

        [BsonElement("serverName")]
        public string ServerName { get; set; }

        [BsonElement("serverIpAddress")]
        public string ServerIpAddress { get; set; }

        [BsonElement("logData")]
        public string LogData { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

