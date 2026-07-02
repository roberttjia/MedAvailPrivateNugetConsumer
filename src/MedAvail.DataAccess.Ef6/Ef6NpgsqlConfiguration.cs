using System.Data.Entity;
using Npgsql;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// EF6 DbConfiguration for PostgreSQL via EntityFramework6.Npgsql.
    /// Applied to every context in this assembly via the [DbConfigurationType] attribute.
    /// </summary>
    public sealed class Ef6NpgsqlConfiguration : DbConfiguration
    {
        public Ef6NpgsqlConfiguration()
        {
            SetProviderServices("Npgsql", NpgsqlServices.Instance);
            SetProviderFactory("Npgsql", NpgsqlFactory.Instance);
            SetDefaultConnectionFactory(new NpgsqlConnectionFactory());
        }
    }
}
