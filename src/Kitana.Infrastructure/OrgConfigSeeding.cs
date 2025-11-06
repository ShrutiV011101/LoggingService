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
    public class OrgConfigSeeding : IEntityTypeConfiguration<OrgConfig>
    {
        public OrgConfig orgSettings { get; set; }

        public void Configure(EntityTypeBuilder<OrgConfig> builder)
        {
            builder
              .HasData(
                new OrgConfig {OrgConfigId = 101, OrgCode = "Org1", OrgConfigs = "{ 'LogLimit': 5000, 'RetentionPeriod': 30, 'PlanType': 'Basic'}", IsActive = true, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now },
                new OrgConfig { OrgConfigId = 102, OrgCode = "Org2", OrgConfigs = "{ 'LogLimit': 10000, 'RetentionPeriod': 45, 'PlanType': 'Pro'}", IsActive = true, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now },
                new OrgConfig { OrgConfigId = 103, OrgCode = "Org3", OrgConfigs = "{ 'LogLimit': 20000, 'RetentionPeriod': 60, 'PlanType': 'Premium'}", IsActive = true, CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now }
            );
        }
    }
}
