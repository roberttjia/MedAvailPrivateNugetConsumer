using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). GenerateMockPackageMovementXML in PostgreSQL is a PROCEDURE with a
    /// REFCURSOR OUT parameter. All three calling patterns wrap the CALL in a
    /// transaction and FETCH from the cursor explicitly.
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
            cmd.CommandText = "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1, @cursor)";
            cmd.Parameters.AddWithValue("@p0", medCenterSerialNumber);
            cmd.Parameters.AddWithValue("@p1", packagesPerLoadSlot);
            cmd.Parameters.Add(new NpgsqlParameter("@cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = reader.FieldCount >= 1 ? reader.FieldCount : 1,
                RowCount = 0
            };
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
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1, @cursor)";
            cmd.Parameters.AddWithValue("@p0", medCenterSerialNumber);
            cmd.Parameters.AddWithValue("@p1", packagesPerLoadSlot);
            cmd.Parameters.Add(new NpgsqlParameter("@cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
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
        /// Wraps in a transaction and FETCHes from the refcursor explicitly.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1, @cursor)";
            cmd.Parameters.AddWithValue("@p0", medCenterSerialNumber);
            cmd.Parameters.AddWithValue("@p1", packagesPerLoadSlot);
            cmd.Parameters.Add(new NpgsqlParameter("@cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = reader.HasRows,
                FieldCount = reader.FieldCount >= 1 ? reader.FieldCount : 1,
                RowCount = 0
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
