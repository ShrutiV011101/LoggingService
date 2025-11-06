using System;
using System.Collections.Generic;

namespace Kitana.Api.KitanaCore.Models;

public partial class Organization
{
    public int OrgId { get; set; }

    public int? OrgConfigId { get; set; }

    public virtual OrgConfig OrgConfig { get; set; }
}
