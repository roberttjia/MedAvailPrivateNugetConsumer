using System;
using System.Data;
using Npgsql;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a query against package_id_map (resolved via search_path), and
    ///   - a stored procedure (removemedcenter) that is a PROCEDURE with INOUT
    ///     REFCURSOR; called via CALL inside a transaction that is always rolled back.
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Runs a read-only query against package_id_map (resolved via search_path).
        /// Returns the row count it could read.
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM package_id_map;";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>
        /// Invokes removemedcenter inside a transaction that is ALWAYS rolled back,
        /// so the stored-procedure path executes but nothing is persisted. Use a
        /// non-existent serial number so no rows match even before the rollback.
        /// Returns true if the proc executed without error.
        /// </summary>
        public bool InvokeRemoveMedCenterInRollback(string nonExistentSerial)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "CALL removemedcenter(@p_medcenterserialnumber, @p_username, @p_ticketnumber, 'result_cursor')";
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", nonExistentSerial));
                cmd.Parameters.Add(new NpgsqlParameter("@p_username", "xdb-test"));
                cmd.Parameters.Add(new NpgsqlParameter("@p_ticketnumber", "xdb-test"));
                cmd.ExecuteNonQuery();

                // Drain the cursor (may be empty for a non-existent serial).
                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
                using var reader = fetchCmd.ExecuteReader();
                do { while (reader.Read()) { /* drain */ } } while (reader.NextResult());
                reader.Close();

                return true;
            }
            finally
            {
                tx.Rollback();
            }
        }

        /// <summary>Generates a serial number that will not match any med center.</summary>
        public static string NewNonExistentSerial() => $"XDBTEST-{Guid.NewGuid():N}".Substring(0, 24);
    }
}
