using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). GenerateMockPackageMovementXML is a PostgreSQL PROCEDURE with a
    /// REFCURSOR OUT parameter. Results are read by fetching from the cursor inside
    /// a transaction.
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
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@medcenterserialnumber", NpgsqlDbType.Text, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@numberofpackagesperlotslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("ref", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "ref"
            });
            cmd.ExecuteNonQuery();

            using var cmd2 = conn.CreateCommand();
            cmd2.Transaction = tx;
            cmd2.CommandText = "FETCH ALL FROM ref";
            using var reader = cmd2.ExecuteReader();

            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
            reader.Close();

            tx.Commit();
            return info;
        }

        /// <summary>
        /// Same proc, but materialized into a DataTable via NpgsqlDataAdapter.Fill
        /// (the classic disconnected ADO.NET pattern). The cursor must be fetched
        /// inside a transaction before the adapter can fill from it.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementDataTable(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@medcenterserialnumber", NpgsqlDbType.Text, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@numberofpackagesperlotslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("ref", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "ref"
            });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM ref";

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
        /// Calls the proc via a PostgreSQL CALL statement (raw SQL text) rather than
        /// CommandType.StoredProcedure. Wraps in a transaction and fetches from the
        /// REFCURSOR explicitly.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL GenerateMockPackageMovementXML(@medcenterserialnumber, @numberofpackagesperlotslot, @ref);";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(Param("@medcenterserialnumber", NpgsqlDbType.Text, medCenterSerialNumber));
            cmd.Parameters.Add(Param("@numberofpackagesperlotslot", NpgsqlDbType.Integer, packagesPerLoadSlot));
            cmd.Parameters.Add(new NpgsqlParameter("@ref", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "ref"
            });
            cmd.ExecuteNonQuery();

            using var cmd2 = conn.CreateCommand();
            cmd2.Transaction = tx;
            cmd2.CommandText = "FETCH ALL FROM ref";
            using var reader = cmd2.ExecuteReader();

            var info = new StoredProcResultInfo
            {
                ReturnedResultSet = reader.HasRows,
                FieldCount = reader.FieldCount
            };
            while (reader.Read()) info.RowCount++;
            reader.Close();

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
