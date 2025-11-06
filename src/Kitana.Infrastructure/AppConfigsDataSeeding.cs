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
    public class AppConfigsDataSeeding : IEntityTypeConfiguration<AppConfig>
    {
        public AppConfig appSettings { get; set; }
        public void Configure(EntityTypeBuilder<AppConfig> builder)
        {
            builder
                .HasData(
                new AppConfig
                {
                    AppConfigId = 100,
                    AppCode = "E001",
                    AppConfigs = "{" +
                  "'Retention_Period': 7," +
                  "'Pagination_Configuration': 50, " +
                  "'Event Allowed': " +
                  "[" +
                  "'check_in', " +
                  "'check_out'" +
                  "]  " +
                  "}",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                },
                new AppConfig
                {
                    AppConfigId = 101,
                    AppCode = "E002",
                    AppConfigs = "{" +
                    "'Retention_Period': 15, " +
                    "'Pagination_Configuration': 50, " +
                    "'Event Allowed': " +
                    "['check_in'," +
                    "'check_out'" +
                    "] " +
                    "}",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                }
              );
        }
    }
} 
