using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET invocation of a result-set-returning stored procedure in MedAvailDB
    /// (Core). medavaildb_dbo.generatemockpackagemovementxml is a PostgreSQL PROCEDURE
    /// with an INOUT REFCURSOR parameter. All three calling patterns use the
    /// CALL + FETCH pattern inside a transaction.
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
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText =
                    "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                    "p_medcenterserialnumber => $1, p_numberofpackagesperloadslot => $2, " +
                    "p_result_cursor => 'result_cursor')";
                cmd.Parameters.Add(new NpgsqlParameter { Value = medCenterSerialNumber, NpgsqlDbType = NpgsqlDbType.Citext });
                cmd.Parameters.Add(new NpgsqlParameter { Value = packagesPerLoadSlot, NpgsqlDbType = NpgsqlDbType.Integer });
                cmd.ExecuteNonQuery();

                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM \"result_cursor\"";
                using var reader = fetchCmd.ExecuteReader();
                var info = new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = reader.FieldCount };
                while (reader.Read()) info.RowCount++;
                reader.Close();
                tx.Commit();
                return info;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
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
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText =
                    "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                    "p_medcenterserialnumber => $1, p_numberofpackagesperloadslot => $2, " +
                    "p_result_cursor => 'result_cursor')";
                cmd.Parameters.Add(new NpgsqlParameter { Value = medCenterSerialNumber, NpgsqlDbType = NpgsqlDbType.Citext });
                cmd.Parameters.Add(new NpgsqlParameter { Value = packagesPerLoadSlot, NpgsqlDbType = NpgsqlDbType.Integer });
                cmd.ExecuteNonQuery();

                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM \"result_cursor\"";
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
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Calls the proc via raw CALL text rather than CommandType.StoredProcedure.
        /// Uses the same CALL+FETCH pattern as the other methods.
        /// </summary>
        public StoredProcResultInfo GenerateMockPackageMovementExec(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                // Note: CommandType stays Text (the default) — deliberately not StoredProcedure.
                cmd.CommandText =
                    "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
                    "p_medcenterserialnumber => $1, p_numberofpackagesperloadslot => $2, " +
                    "p_result_cursor => 'result_cursor')";
                cmd.Parameters.Add(new NpgsqlParameter { Value = medCenterSerialNumber, NpgsqlDbType = NpgsqlDbType.Citext });
                cmd.Parameters.Add(new NpgsqlParameter { Value = packagesPerLoadSlot, NpgsqlDbType = NpgsqlDbType.Integer });
                cmd.ExecuteNonQuery();

                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM \"result_cursor\"";
                using var reader = fetchCmd.ExecuteReader();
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
