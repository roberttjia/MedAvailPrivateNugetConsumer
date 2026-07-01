using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// Exercises PostgreSQL cross-schema access from a single connection:
    ///   - a query against package_id_map (cross-database in SQL Server becomes
    ///     a local table in PostgreSQL when schemas are merged), and
    ///   - a stored procedure (RemoveMedCenter) that is always rolled back.
    ///
    /// Connected to MedAvailDB (Core).
    /// </summary>
    public sealed class AdoCrossDatabaseRepository : AdoRepositoryBase
    {
        public AdoCrossDatabaseRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.Core) { }

        /// <summary>
        /// Counts rows in package_id_map. In PostgreSQL, cross-database queries are
        /// not supported; the table is accessed locally (search_path or same schema).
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
        /// Use a non-existent serial number so no rows match even before the rollback.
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
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "RemoveMedCenter";
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add(Param("@medcenterserialnumber", NpgsqlDbType.Text, nonExistentSerial));
                cmd.Parameters.Add(Param("@username", NpgsqlDbType.Text, "xdb-test"));
                cmd.Parameters.Add(Param("@ticketnumber", NpgsqlDbType.Text, "xdb-test"));

                cmd.ExecuteNonQuery();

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
