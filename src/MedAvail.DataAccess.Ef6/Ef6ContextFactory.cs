using System;
using Microsoft.EntityFrameworkCore;
using MedAvail.Common;
using MedAvail.DataAccess.Ef6.Contexts;

namespace MedAvail.DataAccess.Ef6
{
    /// <summary>
    /// Creates EF Core contexts wired to the correct database via the shared
    /// connection-string provider. This is the single point binding EF Core to
    /// a database for the Ef6 project (now migrated from EF6 to EF Core).
    /// </summary>
    public sealed class Ef6ContextFactory
    {
        private readonly IConnectionStringProvider _connections;

        public Ef6ContextFactory(IConnectionStringProvider connections)
        {
            _connections = connections ?? throw new ArgumentNullException(nameof(connections));
        }

        public PackageManagementEf6Context CreatePackageManagement()
        {
            var options = new DbContextOptionsBuilder<PackageManagementEf6Context>()
                .UseNpgsql(_connections.GetConnectionString(MedAvailDatabase.PackageManagement))
                .Options;
            return new PackageManagementEf6Context(options);
        }

        public CoreEf6Context CreateCore()
        {
            var options = new DbContextOptionsBuilder<CoreEf6Context>()
                .UseNpgsql(_connections.GetConnectionString(MedAvailDatabase.Core))
                .Options;
            return new CoreEf6Context(options);
        }
    }
}
