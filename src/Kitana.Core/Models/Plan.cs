using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Kitana.Api.KitanaCore.Models;

public class Plan
{
    public int PlanId { get; set; }
    [RegularExpression(@"^\d*[1-9]\d*$", ErrorMessage = " Log Limit should not be Zero")]
    public int Loglimit { get; set; }
    [RegularExpression(@"^\d*[1-9]\d*$", ErrorMessage = " Retention period should not be Zero")]
    public int RetentionPeriod { get; set; }

    public string PlanType { get; set; }
}
