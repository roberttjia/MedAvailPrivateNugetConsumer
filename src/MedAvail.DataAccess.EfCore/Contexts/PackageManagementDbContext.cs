using Microsoft.EntityFrameworkCore;
using MedAvail.DataAccess.EfCore.Entities;

namespace MedAvail.DataAccess.EfCore.Contexts;

/// <summary>
/// EF Core context bound to MedAvailPackageManagementDb. One context per database
/// — the entity-to-database association lives in the (context, connection) pair.
/// </summary>
public class PackageManagementDbContext : DbContext
{
    public PackageManagementDbContext(DbContextOptions<PackageManagementDbContext> options)
        : base(options) { }

    public DbSet<PackageDefinitionEntity> PackageDefinitions => Set<PackageDefinitionEntity>();
    public DbSet<PackageIdMapEntity> PackageIdMaps => Set<PackageIdMapEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // package_id_map is keyless (no PK in the DB); query-only via the model.
        modelBuilder.Entity<PackageIdMapEntity>().HasNoKey().ToTable("package_id_map");

        // package_definition: match PostgreSQL numeric precision/scale and handle
        // bit→numeric column mappings and the auditid_ma bigint column.
        modelBuilder.Entity<PackageDefinitionEntity>(e =>
        {
            e.Property(p => p.PackageHeight).HasColumnType("numeric(5,2)").HasColumnName("package_height");
            e.Property(p => p.PackageWidth).HasColumnType("numeric(5,2)").HasColumnName("package_width");
            e.Property(p => p.PackageLength).HasColumnType("numeric(5,2)").HasColumnName("package_length");
            e.Property(p => p.CapDiameter).HasColumnType("numeric(5,2)").HasColumnName("cap_diameter");
            e.Property(p => p.CapLength).HasColumnType("numeric(5,2)").HasColumnName("cap_length");
            e.Property(p => p.Weight).HasColumnType("numeric(5,2)").HasColumnName("weight");
            e.Property(p => p.PackageSize).HasColumnType("numeric(12,3)").HasColumnName("package_size");
            // bit → numeric conversions: store bool as 0/1 integer in the numeric column
            e.Property(p => p.Cap).HasConversion<int>().HasColumnName("cap");
            e.Property(p => p.Valid).HasConversion<int>().HasColumnName("valid");
            e.Property(p => p.ControlledSubstance).HasConversion<int>().HasColumnName("controlled_substance");
            e.Property(p => p.IsDemoPackage).HasConversion<int>().HasColumnName("is_demo_package");
            // auditid_ma is BIGINT in PostgreSQL (was rowversion/timestamp in SQL Server)
            // Remove [Timestamp] behavior — it is no longer a rowversion
            e.Property(p => p.AuditId).IsConcurrencyToken(false).ValueGeneratedNever().HasColumnName("auditid_ma");
        });

        base.OnModelCreating(modelBuilder);
    }
}
