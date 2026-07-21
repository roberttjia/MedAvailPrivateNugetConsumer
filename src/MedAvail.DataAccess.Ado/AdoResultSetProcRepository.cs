using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of generatemockpackagemovementxml in MedAvailDB (Core).
    /// In PostgreSQL this is a PROCEDURE with an INOUT REFCURSOR parameter
    /// (p_result_cursor). All three calling patterns use CALL + FETCH inside a
    /// transaction to obtain the result set.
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

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@p_medcenterserialnumber", NpgsqlDbType.Citext, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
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
        /// (the classic disconnected ADO.NET pattern). Uses CALL + FETCH pattern
        /// since the proc is a PostgreSQL PROCEDURE with REFCURSOR.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@p_medcenterserialnumber", NpgsqlDbType.Citext, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";

            var table = new DataTable();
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
        /// Calls the proc via raw CALL text rather than CommandType.StoredProcedure.
        /// Note: CommandType stays Text (the default) — deliberately not StoredProcedure.
        /// Uses CALL + FETCH pattern since the proc is a PostgreSQL PROCEDURE with REFCURSOR.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            // Note: CommandType stays Text (the default) — deliberately not StoredProcedure.
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@p_medcenterserialnumber", NpgsqlDbType.Citext, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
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
