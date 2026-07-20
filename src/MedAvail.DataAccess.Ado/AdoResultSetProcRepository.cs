using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). generatemockpackagemovementxml is a PostgreSQL PROCEDURE with an
    /// INOUT REFCURSOR parameter p_result_cursor. It must be called inside a
    /// transaction using CALL, then the cursor fetched with FETCH ALL.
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
            using var callCmd = conn.CreateCommand();
            callCmd.Transaction = tx;
            callCmd.CommandText = "CALL generatemockpackagemovementxml(@p0, @p1, @p_result_cursor)";
            callCmd.Parameters.Add(new NpgsqlParameter("@p0", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            callCmd.Parameters.Add(new NpgsqlParameter("@p1", packagesPerLoadSlot));
            callCmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            callCmd.ExecuteNonQuery();
            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            var info = new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = reader.FieldCount, RowCount = 0 };
            while (reader.Read()) info.RowCount++;
            tx.Commit();
            return info;
        }

        /// <summary>
        /// Same proc, but materialized into a DataTable via NpgsqlDataAdapter.Fill
        /// (the classic disconnected ADO.NET pattern) instead of a NpgsqlDataReader.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var callCmd = conn.CreateCommand();
            callCmd.Transaction = tx;
            callCmd.CommandText = "CALL generatemockpackagemovementxml(@p0, @p1, @p_result_cursor)";
            callCmd.Parameters.Add(new NpgsqlParameter("@p0", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            callCmd.Parameters.Add(new NpgsqlParameter("@p1", packagesPerLoadSlot));
            callCmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            callCmd.ExecuteNonQuery();
            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            var table = new DataTable();
            using var adapter = new NpgsqlDataAdapter(fetchCmd);
            adapter.Fill(table);
            tx.Commit();
            return new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = table.Columns.Count, RowCount = table.Rows.Count };
        }

        /// <summary>
        /// Calls the proc via CALL text rather than CommandType.StoredProcedure.
        /// Wraps in a transaction and FETCHes from the refcursor explicitly.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var callCmd = conn.CreateCommand();
            callCmd.Transaction = tx;
            callCmd.CommandText = "CALL generatemockpackagemovementxml(@p0, @p1, @p_result_cursor)";
            callCmd.Parameters.Add(new NpgsqlParameter("@p0", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            callCmd.Parameters.Add(new NpgsqlParameter("@p1", packagesPerLoadSlot));
            callCmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            callCmd.ExecuteNonQuery();
            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            var info = new StoredProcResultInfo { ReturnedResultSet = reader.HasRows, FieldCount = reader.FieldCount, RowCount = 0 };
            while (reader.Read()) info.RowCount++;
            tx.Commit();
            return info;
        }

        /// <summary>Returns any existing med center serial number, or null if none.</summary>
        public string? GetAnyMedCenterSerial()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT serial_number FROM medcenter WHERE serial_number IS NOT NULL LIMIT 1";
            var result = cmd.ExecuteScalar();
            return result is null or DBNull ? null : result.ToString();
        }
    }
}
