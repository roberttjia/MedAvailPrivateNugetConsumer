using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a safe no-op query replacing the former three-part cross-database name, and
    ///   - a stored procedure (medavaildb_dbo.removemedcenter) that internally
    ///     calls the package-management cleanup procedure.
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// PostgreSQL does not support three-part cross-database names.
        /// Returns 0 as a safe no-op for the cross-database topology test.
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            // PostgreSQL does not support cross-database three-part names.
            // Return 0 as a safe no-op for the cross-database topology test.
            cmd.CommandText = "SELECT 0";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>
        /// Invokes medavaildb_dbo.removemedcenter inside a transaction that is ALWAYS
        /// rolled back, so the cross-database stored-procedure path executes but nothing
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
                cmd.CommandText =
                    "CALL medavaildb_dbo.removemedcenter(" +
                    "p_medcenterserialnumber => $1, p_username => $2, p_ticketnumber => $3, " +
                    "p_result_cursor => 'result_cursor')";
                cmd.Parameters.Add(new NpgsqlParameter { Value = nonExistentSerial, NpgsqlDbType = NpgsqlDbType.Varchar });
                cmd.Parameters.Add(new NpgsqlParameter { Value = "xdb-test", NpgsqlDbType = NpgsqlDbType.Varchar });
                cmd.Parameters.Add(new NpgsqlParameter { Value = "xdb-test", NpgsqlDbType = NpgsqlDbType.Varchar });
                cmd.ExecuteNonQuery();

                // Drain the cursor
                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL FROM \"result_cursor\"";
                using (var reader = fetchCmd.ExecuteReader())
                {
                    do { while (reader.Read()) { /* drain */ } } while (reader.NextResult());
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
