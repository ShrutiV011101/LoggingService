using Kitana.Api.KitanaCore.Models;
using Kitana.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.Data.Common;
namespace Kitana.Infrastructure
{
    public class KitanaDBContext : DbContext
    {

        public OrgConfigSeeding OrgSeeding { get; set; }

        public AppConfigsDataSeeding AppConfigSeeding { get; set; }

        public KitanaDBContext(DbContextOptions options) : base(options)
        {

        }
        public virtual DbSet<AppConfig> AppConfigs { get; set; }

        public virtual DbSet<Application> Applications { get; set; }

        public virtual DbSet<Event> Events { get; set; }

        public virtual DbSet<OrgConfig> OrgConfigs { get; set; }

        public virtual DbSet<Organization> Organizations { get; set; }
        public virtual DbSet<Plan> Plans { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<OrgConfig>(entity =>
            {
                entity.HasKey(e => e.OrgConfigId).HasName("PK__orgConfi__1414B82B44CE37A7");

                entity.ToTable("orgConfigs");

                entity.Property(e => e.OrgConfigId).HasColumnName("orgConfigId");
                entity.Property(e => e.CreatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("createdAt");
                entity.Property(e => e.IsActive).HasColumnName("isActive");
                entity.Property(e => e.OrgCode).HasColumnName("orgCode");
                entity.Property(e => e.OrgConfigs).HasColumnName("orgConfig");
                entity.Property(e => e.UpdatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("updatedAt");
            });

            modelBuilder.Entity<Organization>(entity =>
            {
                entity.HasKey(e => e.OrgId).HasName("PK__organiza__3581FB981885BDC1");

                entity.ToTable("organizations");

                entity.Property(e => e.OrgId).HasColumnName("orgId");
                entity.Property(e => e.OrgConfigId).HasColumnName("orgConfigId");

                entity.HasOne(d => d.OrgConfig).WithMany(p => p.Organizations)
                    .HasForeignKey(d => d.OrgConfigId)
                    .HasConstraintName("FK__organizat__orgCo__47DBAE45");
            });

            modelBuilder.Entity<AppConfig>(entity =>
            {
                entity.HasKey(e => e.AppConfigId).HasName("PK__appConfi__323C19CDE3DC7F35");

                entity.ToTable("appConfigs");

                entity.Property(e => e.AppConfigId).HasColumnName("appConfigId");
                entity.Property(e => e.AppCode).HasColumnName("appCode");
                entity.Property(e => e.AppConfigs).HasColumnName("appConfig");
                entity.Property(e => e.CreatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("createdAt");
                entity.Property(e => e.IsActive).HasColumnName("isActive");
                entity.Property(e => e.OrgId).HasColumnName("orgId");
                entity.Property(e => e.UpdatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("updatedAt");

                entity.HasOne(d => d.Org).WithMany(p => p.AppConfigs)
                    .HasForeignKey(d => d.OrgId)
                    .HasConstraintName("FK__appConfig__orgId__4AB81AF0");
            });

            modelBuilder.Entity<Application>(entity =>
            {
                entity.HasKey(e => e.AppId).HasName("PK__applicat__C00006D5C1821CF9");

                entity.ToTable("applications");

                entity.Property(e => e.AppId).HasColumnName("appId");
                entity.Property(e => e.AppConfigId).HasColumnName("appConfigId");

                entity.HasOne(d => d.AppConfig).WithMany(p => p.Applications)
                    .HasForeignKey(d => d.AppConfigId)
                    .HasConstraintName("FK__applicati__appCo__4D94879B");
            });

            modelBuilder.Entity<Event>(entity =>
            {
                entity.HasKey(e => e.EventId).HasName("PK__events__2DC7BD09FFD0B417");

                entity.ToTable("events");

                entity.Property(e => e.EventId).HasColumnName("eventId");
                entity.Property(e => e.ActionTitle).HasColumnName("actionTitle");
                entity.Property(e => e.AppConfigId).HasColumnName("appConfigId");
                entity.Property(e => e.CreatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("createdAt");
                entity.Property(e => e.TargetType).HasColumnName("targetType");
                entity.Property(e => e.UpdatedAt)
                    .HasColumnType("datetime")
                    .HasColumnName("updatedAt");
                entity.Property(e => e.EventCode).HasColumnName("eventCode");
                entity.Property(e => e.IsActive).HasColumnName("isActive");


                entity.HasOne(d => d.AppConfig).WithMany(p => p.Events)
                    .HasForeignKey(d => d.AppConfigId)
                    .HasConstraintName("FK__events__appConfi__5070F446");
            });

            

            modelBuilder.Entity<Plan>(entity =>
            {
                entity.HasKey(e => e.PlanId).HasName("PK__plans__A2942D386A090A3F");

                entity.ToTable("plans");

                entity.Property(e => e.PlanId).HasColumnName("planId");
                entity.Property(e => e.Loglimit).HasColumnName("loglimit");
                entity.Property(e => e.PlanType).HasColumnName("planType");
                entity.Property(e => e.RetentionPeriod).HasColumnName("retentionPeriod");
            });

            modelBuilder.ApplyConfiguration(new PlanSeeding());
            modelBuilder.ApplyConfiguration(new OrgConfigSeeding());
            modelBuilder.ApplyConfiguration(new AppConfigsDataSeeding());


        }


        public class KitanaDbContextFactory : IDesignTimeDbContextFactory<KitanaDBContext>
        {
            public KitanaDBContext CreateDbContext(string[] args)
            {
                IConfiguration config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .Build();

                var optionsBuilder = new DbContextOptionsBuilder<KitanaDBContext>();
                var conn = config.GetConnectionString("ConnectionString");
                optionsBuilder.UseSqlServer(conn, b => b.MigrationsAssembly("Kitana.Api"));
                return new KitanaDBContext(optionsBuilder.Options);
            }
        }
    }
}

