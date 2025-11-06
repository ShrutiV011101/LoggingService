using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace Kitana.Api.KitanaCore.Models;

public class Event
{
    public int EventId { get; set; }

    public int AppConfigId { get; set; }

    public string ActionTitle { get; set; }

    public string TargetType { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string EventCode { get; set; }

    public bool IsActive { get; set; } = true;

    [JsonIgnore]
    public virtual AppConfig AppConfig { get; set; }
}
