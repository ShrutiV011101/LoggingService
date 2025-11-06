using Kitana.Api.KitanaCore.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kitana.Infrastructure
{
    public class PlanSeeding : IEntityTypeConfiguration<Plan>
    {
        public Plan plan { get; set; }
    
        public void Configure(EntityTypeBuilder<Plan> builder)
        {
            builder
              .HasData(
                new Plan { PlanId = 1,Loglimit = 5000,RetentionPeriod = 30 , PlanType = "Basic" },
                new Plan { PlanId = 2,Loglimit = 10000, RetentionPeriod = 45, PlanType = "Pro" },
                new Plan { PlanId = 3,Loglimit = 20000, RetentionPeriod = 60, PlanType = "Premium" }
            );
        }
    }
}
