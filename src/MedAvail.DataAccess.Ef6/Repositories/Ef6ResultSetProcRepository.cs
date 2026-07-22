using System.Data;
using System.Data.Entity;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the result-set-returning proc
    /// medavaildb_dbo.generatemockpackagemovementxml (MedAvailDB / Core).
    /// The PostgreSQL procedure uses an INOUT REFCURSOR parameter; the method
    /// opens a transaction on the EF6 context's underlying NpgsqlConnection,
    /// CALLs the procedure, then FETCHes ALL rows from the cursor.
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
            if (conn.State != ConnectionState.Open)
                conn.Open();

            // EF6 transaction — cursors require an active transaction in PostgreSQL
            using var efTx = ctx.Database.BeginTransaction();
            var npgsqlTx = (NpgsqlTransaction)efTx.UnderlyingTransaction;

            using var cmd = new NpgsqlCommand(
                "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                "@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)",
                conn, npgsqlTx);

            // p_medcenterserialnumber is CITEXT — must bind as Citext, not Text
            cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlDbType.Citext)
                { Value = medCenterSerialNumber });
            cmd.Parameters.Add(new NpgsqlParameter("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer)
                { Value = packagesPerLoadSlot });
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "result_cursor"
            });

            cmd.ExecuteNonQuery();

            var cursorName = (string)cmd.Parameters["@p_result_cursor"].Value!;
            using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\"", conn, npgsqlTx);
            using var reader = fetchCmd.ExecuteReader();

            var rowCount = 0;
            var fieldCount = reader.FieldCount;
            while (reader.Read()) rowCount++;

            efTx.Commit();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = fieldCount,
                RowCount = rowCount
            };
        }
    }
}
