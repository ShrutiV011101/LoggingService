using System;
using System.Collections.Generic;

namespace Kitana.Api.KitanaCore.Models;

public partial class AppConfig
{
    public int AppConfigId { get; set; }

    public string AppCode { get; set; }

    public string AppConfigs { get; set; }

    public bool? IsActive { get; set; }

    public int OrgId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();

    public virtual OrgConfig Org { get; set; }
}
