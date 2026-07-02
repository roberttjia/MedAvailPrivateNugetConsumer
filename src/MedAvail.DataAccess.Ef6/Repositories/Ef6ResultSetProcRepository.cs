using System.Data.Entity;
using Npgsql;
using System.Linq;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the result-set-returning proc
    /// GenerateMockPackageMovementXML (MedAvailDB / Core). EF6 runs a
    /// result-returning proc via Database.SqlQuery&lt;T&gt;; the proc returns a
    /// single (XML) column, read here as string.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();

            var rows = ctx.Database
                .SqlQuery<string>(
                    "SELECT * FROM GenerateMockPackageMovementXML(@p0, @p1)",
                    new NpgsqlParameter("@p0", medCenterSerialNumber),
                    new NpgsqlParameter("@p1", packagesPerLoadSlot))
                .ToList();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = 1,
                RowCount = rows.Count
            };
        }
    }
}
