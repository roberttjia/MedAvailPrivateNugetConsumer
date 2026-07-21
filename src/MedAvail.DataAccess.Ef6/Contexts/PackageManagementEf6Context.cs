using Microsoft.EntityFrameworkCore;
using MedAvail.DataAccess.Ef6.Entities;

namespace MedAvail.DataAccess.Ef6.Contexts
{
    /// <summary>
    /// EF Core context bound to MedAvailPackageManagementDb. The context is
    /// constructed with DbContextOptions supplied by the factory so the connection
    /// string is provided by the shared connection-string provider.
    /// </summary>
    public class PackageManagementEf6Context : DbContext
    {
        public PackageManagementEf6Context(DbContextOptions<PackageManagementEf6Context> options)
            : base(options) { }

        public DbSet<PackageDefinitionEf6> PackageDefinitions { get; set; } = null!;
        public DbSet<PackageIdMapEf6> PackageIdMaps { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PackageIdMapEf6>().HasNoKey().ToTable("package_id_map");

            modelBuilder.Entity<PackageDefinitionEf6>(e =>
            {
                e.Property(p => p.PackageSize).HasColumnType("numeric(12,3)");
                e.Property(p => p.PackageHeight).HasColumnType("numeric(5,2)");
                e.Property(p => p.PackageWidth).HasColumnType("numeric(5,2)");
                e.Property(p => p.PackageLength).HasColumnType("numeric(5,2)");
                e.Property(p => p.CapDiameter).HasColumnType("numeric(5,2)");
                e.Property(p => p.CapLength).HasColumnType("numeric(5,2)");
                e.Property(p => p.Weight).HasColumnType("numeric(5,2)").HasColumnName("weight");

                // cap, valid, controlled_substance, is_demo_package are NUMERIC in PostgreSQL
                // (formerly BIT in SQL Server) — store bool as 0/1 integer.
                e.Property(p => p.Cap).HasConversion<int>().HasColumnName("cap");
                e.Property(p => p.Valid).HasConversion<int>().HasColumnName("valid");
                e.Property(p => p.ControlledSubstance).HasConversion<int>();
                e.Property(p => p.IsDemoPackage).HasConversion<int>();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
