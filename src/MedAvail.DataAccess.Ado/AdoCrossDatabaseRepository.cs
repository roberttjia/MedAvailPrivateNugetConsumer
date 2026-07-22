using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a cross-schema query (medavaildb_dbo -> medavailpackagemanagementdb_dbo), and
    ///   - a stored procedure (medavaildb_dbo.removemedcenter) that internally
    ///     calls medavailpackagemanagementdb_dbo.permanentlydeleteallpackagesformedcenter.
    ///
    /// This is the "same server, multiple schemas in one PostgreSQL database"
    /// topology that replaces the SQL Server "same server, multiple databases" model.
    /// Connected to MedAvailDB.
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Runs a read-only query that references a table in another schema via
        /// a schema-qualified name, while connected to MedAvailDB. Returns the
        /// row count it could read (proves cross-schema name resolution works).
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT COUNT(*) FROM medavailpackagemanagementdb_dbo.package_id_map;";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>
        /// Invokes medavaildb_dbo.removemedcenter inside a transaction that is
        /// ALWAYS rolled back, so the cross-schema stored-procedure path executes
        /// but nothing is persisted. Use a non-existent serial number so no rows
        /// match even before the rollback. Returns true if the proc executed
        /// without error.
        ///
        /// removemedcenter is a PostgreSQL PROCEDURE with INOUT REFCURSOR; the
        /// cursor is drained and discarded.
        /// </summary>
        public bool InvokeRemoveMedCenterInRollback(string nonExistentSerial)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var cmd = new NpgsqlCommand(
                    "CALL medavaildb_dbo.removemedcenter(" +
                    "@p_medcenterserialnumber, @p_username, @p_ticketnumber, @p_result_cursor)",
                    conn, tx);
                cmd.CommandTimeout = 60;

                cmd.Parameters.Add(Param("@p_medcenterserialnumber", NpgsqlDbType.Varchar, nonExistentSerial));
                cmd.Parameters.Add(Param("@p_username", NpgsqlDbType.Text, "xdb-test"));
                cmd.Parameters.Add(Param("@p_ticketnumber", NpgsqlDbType.Text, "xdb-test"));
                cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor)
                {
                    Direction = ParameterDirection.InputOutput,
                    Value = "result_cursor"
                });

                cmd.ExecuteNonQuery();

                // Drain the cursor (discard results — this is a rollback test)
                var cursorName = (string)cmd.Parameters["@p_result_cursor"].Value!;
                using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\"", conn, tx);
                using (var reader = fetchCmd.ExecuteReader())
                {
                    while (reader.Read()) { /* drain */ }
                }

                return true;
            }
            finally
            {
                // Always roll back — this is a test of the code path, not a real delete.
                tx.Rollback();
            }
        }

        /// <summary>Generates a serial number that will not match any med center.</summary>
        public static string NewNonExistentSerial() => $"XDBTEST-{Guid.NewGuid():N}".Substring(0, 24);
    }
}
