using System;
using System.Collections.Generic;

namespace Kitana.Api.KitanaCore.Models;

public partial class Application
{
    public int AppId { get; set; }

    public int? AppConfigId { get; set; }

    public virtual AppConfig AppConfig { get; set; }
}
