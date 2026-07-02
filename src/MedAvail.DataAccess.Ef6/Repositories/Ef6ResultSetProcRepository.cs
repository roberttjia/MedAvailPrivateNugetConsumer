using System.Linq;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of GenerateMockPackageMovementXML (MedAvailDB / Core).
    /// In PostgreSQL this is a PROCEDURE with a REFCURSOR OUT parameter; we open
    /// a raw NpgsqlConnection via the EF6 DbContext, call the procedure inside
    /// a transaction, then FETCH ALL from the returned cursor.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            ctx.Database.Connection.Open();
            using var tx = ctx.Database.BeginTransaction();
            var conn = (NpgsqlConnection)ctx.Database.Connection;

            using var callCmd = conn.CreateCommand();
            callCmd.CommandText = "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1, @cursor)";
            callCmd.Parameters.AddWithValue("@p0", medCenterSerialNumber);
            callCmd.Parameters.AddWithValue("@p1", packagesPerLoadSlot);
            callCmd.Parameters.Add(new NpgsqlParameter("@cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            callCmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            int rowCount = 0;
            int fieldCount = reader.FieldCount;
            while (reader.Read()) rowCount++;
            tx.Commit();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = fieldCount >= 1 ? fieldCount : 1,
                RowCount = rowCount
            };
        }
    }
}
