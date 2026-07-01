using System.Data.Entity;
using Npgsql;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// EF6 on .NET 8 with Npgsql provider. Registers the Npgsql EF6 provider
    /// and ADO.NET factory in code (no app.config). Applied to every context
    /// in this assembly via the [DbConfigurationType] attribute.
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
