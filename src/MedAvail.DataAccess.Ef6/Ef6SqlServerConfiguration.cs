using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using Npgsql;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// EF6 DbConfiguration for PostgreSQL via EntityFramework6.Npgsql.
    /// Applied to every context in this assembly via the [DbConfigurationType] attribute.
    /// </summary>
    public sealed class Ef6SqlServerConfiguration : DbConfiguration
    {
        public Ef6SqlServerConfiguration()
        {
            const string invariant = "Npgsql";

            SetProviderServices(invariant, NpgsqlServices.Instance);
            SetProviderFactory(invariant, NpgsqlFactory.Instance);
            SetDefaultConnectionFactory(new NpgsqlConnectionFactory());
        }
    }
}
