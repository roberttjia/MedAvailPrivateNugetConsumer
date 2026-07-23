using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises data access from a single connection:
    ///   - a local query against package_id_map (the SQL Server cross-database
    ///     three-part-name topology is not supported in PostgreSQL without foreign
    ///     data wrappers; the connection is already to the Core database), and
    ///   - a stored procedure (RemoveMedCenter) that internally removes a med center.
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Runs a read-only query against the local package_id_map table.
        /// NOTE: The original SQL Server implementation used a three-part name
        /// (MedAvailPackageManagementDb.dbo.package_id_map) which is not supported
        /// in PostgreSQL. This queries the local package_id_map in the Core database.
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
        /// back, so the stored-procedure path executes but nothing is persisted.
        /// Use a non-existent serial number so no rows match even before the
        /// rollback. Returns true if the proc executed without error.
        /// </summary>
        public bool InvokeRemoveMedCenterInRollback(string nonExistentSerial)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "RemoveMedCenter";
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add(Param("@MedCenterSerialNumber", NpgsqlDbType.Text, nonExistentSerial));
                cmd.Parameters.Add(Param("@UserName", NpgsqlDbType.Text, "xdb-test"));
                cmd.Parameters.Add(Param("@TicketNumber", NpgsqlDbType.Text, "xdb-test"));

                // RemoveMedCenter emits result sets; drain them.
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
