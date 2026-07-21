using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using Npgsql;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// EF6 on modern .NET (net8) has no app.config-based provider registration,
    /// so the PostgreSQL provider and the ADO.NET provider factory must be
    /// registered in code. Applied to every context in this assembly via the
    /// [DbConfigurationType] attribute.
    /// </summary>
    public sealed class Ef6PostgreSqlConfiguration : DbConfiguration
    {
        public Ef6PostgreSqlConfiguration()
        {
            SetProviderServices("Npgsql", NpgsqlServices.Instance);
            SetProviderFactory("Npgsql", NpgsqlFactory.Instance);
            SetDefaultConnectionFactory(new NpgsqlConnectionFactory());
        }
    }
}
