using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a local query against package_id_map (cross-database three-part names
    ///     are not supported in PostgreSQL; the topology is implemented as multiple
    ///     schemas in one database), and
    ///   - a stored procedure (RemoveMedCenter) that internally calls
    ///     PermanentlyDeleteAllPackagesForMedCenter.
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Counts rows in the local package_id_map table. In PostgreSQL, cross-database
        /// three-part names are not supported; the "cross-database" topology is
        /// implemented as multiple schemas in one database.
        /// </summary>
        public int CountPackageIdMapInPackageManagement()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM package_id_map;";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>
        /// Invokes RemoveMedCenter inside a transaction that is ALWAYS rolled
        /// back, so the cross-database stored-procedure path executes but nothing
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
                cmd.CommandType = CommandType.Text;
                cmd.CommandText = "CALL \"RemoveMedCenter\"(@p0, @p1, @p2)";
                cmd.CommandTimeout = 60;
                cmd.Parameters.AddWithValue("@p0", nonExistentSerial);
                cmd.Parameters.AddWithValue("@p1", "xdb-test");
                cmd.Parameters.AddWithValue("@p2", "xdb-test");

                // RemoveMedCenter may emit result sets; drain them.
                using (var reader = cmd.ExecuteReader())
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
