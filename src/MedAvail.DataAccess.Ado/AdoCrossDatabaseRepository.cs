using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises cross-database access patterns:
    ///   - a stored procedure (removemedcenter) that is a PostgreSQL PROCEDURE
    ///     with an INOUT REFCURSOR parameter, called via CALL + FETCH inside a
    ///     transaction that is always rolled back.
    ///   - a cross-database query that is not supported in PostgreSQL (three-part
    ///     names do not exist in PostgreSQL).
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// PostgreSQL does not support cross-database three-part names.
        /// This operation is not supported in the PostgreSQL migration.
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            // PostgreSQL does not support cross-database three-part names.
            // This operation is not supported in the PostgreSQL migration.
            throw new NotSupportedException(
                "Cross-database queries are not supported in PostgreSQL. " +
                "Use separate connections per database.");
        }

        /// <summary>
        /// Invokes removemedcenter inside a transaction that is ALWAYS rolled
        /// back, so the stored-procedure path executes but nothing is persisted.
        /// Use a non-existent serial number so no rows match even before the
        /// rollback. Returns true if the proc executed without error.
        ///
        /// removemedcenter is a PostgreSQL PROCEDURE with INOUT REFCURSOR
        /// p_result_cursor; it must be called via CALL + FETCH inside a transaction.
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
                    "CALL removemedcenter(@p_medcenterserialnumber, @p_username, @p_ticketnumber, @p_result_cursor)";
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add(Param("@p_medcenterserialnumber", NpgsqlDbType.Varchar, nonExistentSerial));
                cmd.Parameters.Add(Param("@p_username", NpgsqlDbType.Varchar, "xdb-test"));
                cmd.Parameters.Add(Param("@p_ticketnumber", NpgsqlDbType.Varchar, "xdb-test"));
                cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
                cmd.ExecuteNonQuery();

                // Drain the refcursor result sets.
                using var fetchCmd = conn.CreateCommand();
                fetchCmd.Transaction = tx;
                fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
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
