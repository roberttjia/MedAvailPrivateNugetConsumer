using System.Data;
using System.Data.Common;
using System.Data.Entity;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of generatemockpackagemovementxml (MedAvailDB / Core).
    /// In PostgreSQL this is a PROCEDURE with an INOUT REFCURSOR parameter.
    /// EF6's Database.SqlQuery&lt;T&gt; cannot handle CALL + FETCH, so we use
    /// raw ADO.NET via the underlying NpgsqlConnection.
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
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "CALL generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
            cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            cmd.Parameters.Add(new NpgsqlParameter("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer) { Value = packagesPerLoadSlot });
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
            using var reader = fetchCmd.ExecuteReader();

            var rowCount = 0;
            var fieldCount = reader.FieldCount;
            while (reader.Read()) rowCount++;
            tx.Commit();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = fieldCount,
                RowCount = rowCount
            };
        }
    }
}
