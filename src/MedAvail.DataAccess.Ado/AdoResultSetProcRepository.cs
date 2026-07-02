using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). GenerateMockPackageMovementXML returns a single result set (one
    /// FOR XML column) and is read-only (uses table variables), so it is safe to
    /// call repeatedly against a shared database.
    ///
    /// This is the PostgreSQL calling convention; the converted procedure uses a
    /// refcursor OUT parameter.
    /// </summary>
    public sealed class AdoResultSetProcRepository : AdoRepositoryBase
    {
        public AdoResultSetProcRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Text, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));

            using var reader = cmd.ExecuteReader();
            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,     // ExecuteReader always yields a reader
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
            return info;
        }

        /// <summary>
        /// Same proc, but materialized into a DataTable via DataTable.Load
        /// (replaces the SqlDataAdapter.Fill pattern) instead of a reader loop.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Text, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));

            var table = new DataTable();
            using var reader = cmd.ExecuteReader();
            table.Load(reader);

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,     // Load always produces a table
                FieldCount = table.Columns.Count,
                RowCount = table.Rows.Count
            };
        }

        /// <summary>
        /// Calls the proc via raw SQL text rather than CommandType.StoredProcedure.
        /// Wraps the CALL in a transaction and FETCHes from the refcursor so the
        /// result set is returned correctly under Npgsql.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                // Step 1: CALL the procedure, passing a named refcursor.
                using var callCmd = conn.CreateCommand();
                callCmd.Transaction = tx;
                callCmd.CommandText =
                    "CALL GenerateMockPackageMovementXML(@MedCenterSerialNumber, @NumberOfPackagesPerLoadSlot, 'cur1'::refcursor);";
                callCmd.CommandTimeout = 60;
                callCmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Text, medCenterSerialNumber));
                callCmd.Parameters.Add(Param("@NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer, packagesPerLoadSlot));
                callCmd.ExecuteNonQuery();

                // Step 2: FETCH ALL from the refcursor.
                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM cur1;";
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
            catch
            {
                tx.Rollback();
                throw;
            }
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
