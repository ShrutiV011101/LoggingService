using System;
using System.Collections.Generic;

namespace Kitana.Api.KitanaCore.Models;

public partial class OrgConfig
{
    public int OrgConfigId { get; set; }

    public string OrgCode { get; set; }

    public string OrgConfigs { get; set; }

    public bool? IsActive { get; set; } = true;

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<AppConfig> AppConfigs { get; set; } = new List<AppConfig>();

    public virtual ICollection<Organization> Organizations { get; set; } = new List<Organization>();
}
