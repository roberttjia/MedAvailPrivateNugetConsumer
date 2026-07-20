using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the result-set-returning proc
    /// generatemockpackagemovementxml (MedAvailDB / Core). The PostgreSQL target is
    /// a PROCEDURE with INOUT REFCURSOR p_result_cursor. Uses ADO.NET CALL + FETCH
    /// inside a transaction via EF6's ctx.Database.Connection.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            var conn = (NpgsqlConnection)ctx.Database.Connection;
            if (conn.State != ConnectionState.Open) conn.Open();
            using var tx = conn.BeginTransaction();
            using var callCmd = conn.CreateCommand();
            callCmd.Transaction = tx;
            callCmd.CommandText = "CALL generatemockpackagemovementxml(@p0, @p1, @p_result_cursor)";
            callCmd.Parameters.Add(new NpgsqlParameter("@p0", NpgsqlTypes.NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            callCmd.Parameters.Add(new NpgsqlParameter("@p1", packagesPerLoadSlot));
            callCmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            callCmd.ExecuteNonQuery();
            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            var info = new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = 1, RowCount = 0 };
            while (reader.Read()) info.RowCount++;
            tx.Commit();
            return info;
        }
    }
}
