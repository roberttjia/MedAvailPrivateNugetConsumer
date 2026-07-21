using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a cross-schema query (medavaildb -> medavailpackagemanagementdb_dbo schema), and
    ///   - a stored procedure (removemedcenter) that internally calls
    ///     PermanentlyDeleteAllPackagesForMedCenter in the other schema.
    ///
    /// In PostgreSQL, both databases are schemas in one instance. Connected to
    /// MedAvailDB (search_path = medavaildb_dbo).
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
        /// Invokes removemedcenter inside a transaction that is ALWAYS rolled
        /// back, so the cross-schema stored-procedure path executes but nothing
        /// is persisted. Use a non-existent serial number so no rows match even
        /// before the rollback. Returns true if the proc executed without error.
        /// </summary>
        public bool InvokeRemoveMedCenterInRollback(string nonExistentSerial)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "CALL removemedcenter(@p_medcenterserialnumber, @p_username, @p_ticketnumber, @p_result_cursor)";
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add(new NpgsqlParameter("p_medcenterserialnumber", NpgsqlDbType.Varchar) { Value = nonExistentSerial });
                cmd.Parameters.Add(new NpgsqlParameter("p_username", NpgsqlDbType.Varchar) { Value = "xdb-test" });
                cmd.Parameters.Add(new NpgsqlParameter("p_ticketnumber", NpgsqlDbType.Varchar) { Value = "xdb-test" });
                cmd.Parameters.Add(new NpgsqlParameter("p_result_cursor", NpgsqlDbType.Refcursor) { Direction = ParameterDirection.InputOutput, Value = "result_cursor" });
                cmd.ExecuteNonQuery();

                // Drain the cursor
                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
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
