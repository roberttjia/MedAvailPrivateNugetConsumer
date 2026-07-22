using System;
using System.Data;
using System.Data.Common;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of the result-set-returning stored procedure
    /// medavaildb_dbo.generatemockpackagemovementxml (MedAvailDB / Core).
    ///
    /// The PostgreSQL procedure uses an INOUT REFCURSOR parameter. All three
    /// calling methods wrap the CALL in a transaction and FETCH ALL from the
    /// cursor to read the result set.
    /// </summary>
    public sealed class AdoResultSetProcRepository : AdoRepositoryBase
    {
        public AdoResultSetProcRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = new NpgsqlCommand(
                "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                "@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)",
                conn, tx);
            cmd.CommandTimeout = 60;
            cmd.CommandType = CommandType.Text;

            // p_medcenterserialnumber is CITEXT — must bind as Citext, not Text
            cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlDbType.Citext)
                { Value = medCenterSerialNumber });
            cmd.Parameters.Add(Param("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "result_cursor"
            });

            cmd.ExecuteNonQuery();

            var cursorName = (string)cmd.Parameters["@p_result_cursor"].Value!;
            using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\"", conn, tx);
            using var reader = fetchCmd.ExecuteReader();

            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;

            tx.Commit();
            return info;
        }

        /// <summary>
        /// Same proc, but materialized into a DataTable via NpgsqlDataAdapter.Fill
        /// (the classic disconnected ADO.NET pattern). The REFCURSOR pattern requires
        /// a transaction: CALL the proc first, then FETCH ALL into the adapter.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = new NpgsqlCommand(
                "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                "@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)",
                conn, tx);
            cmd.CommandTimeout = 60;

            cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlDbType.Citext)
                { Value = medCenterSerialNumber });
            cmd.Parameters.Add(Param("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "result_cursor"
            });

            cmd.ExecuteNonQuery();

            var cursorName = (string)cmd.Parameters["@p_result_cursor"].Value!;
            using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\"", conn, tx);

            var table = new System.Data.DataTable();
            using var adapter = new NpgsqlDataAdapter(fetchCmd);
            adapter.Fill(table);

            tx.Commit();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = table.Columns.Count,
                RowCount = table.Rows.Count
            };
        }

        /// <summary>
        /// Calls the proc via raw SQL (CALL text) rather than
        /// CommandType.StoredProcedure. Wraps in a transaction and FETCHes from
        /// the refcursor explicitly — mirrors legacy code that builds SQL text or
        /// uses helpers that never set CommandType.StoredProcedure.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            // CommandType stays Text (the default) — deliberately not StoredProcedure.
            using var cmd = new NpgsqlCommand(
                "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                "@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)",
                conn, tx);
            cmd.CommandTimeout = 60;

            cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlDbType.Citext)
                { Value = medCenterSerialNumber });
            cmd.Parameters.Add(Param("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "result_cursor"
            });

            cmd.ExecuteNonQuery();

            var cursorName = (string)cmd.Parameters["@p_result_cursor"].Value!;
            using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\"", conn, tx);
            using var reader = fetchCmd.ExecuteReader();

            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = reader.HasRows,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;

            tx.Commit();
            return info;
        }

        /// <summary>Returns any existing med center serial number, or null if none.</summary>
        public string? GetAnyMedCenterSerial()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT serial_number FROM medcenter WHERE serial_number IS NOT NULL LIMIT 1;";
            var result = cmd.ExecuteScalar();
            return result is null or DBNull ? null : result.ToString();
        }
    }
}
