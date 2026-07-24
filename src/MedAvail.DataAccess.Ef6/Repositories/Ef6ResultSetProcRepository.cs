using System.Data;
using System.Linq;
using System.Data.Entity;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the result-set-returning proc
    /// generatemockpackagemovementxml (MedAvailDB / Core). In PostgreSQL this is a
    /// PROCEDURE with an INOUT REFCURSOR parameter; it must be called via CALL inside
    /// a transaction, then fetched from the cursor.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            var conn = (NpgsqlConnection)ctx.Database.Connection;
            if (conn.State != ConnectionState.Open) conn.Open();

            using var tx = conn.BeginTransaction();
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "CALL generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, 'result_cursor')";
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlTypes.NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            cmd.Parameters.Add(new NpgsqlParameter("@p_numberofpackagesperloadslot", packagesPerLoadSlot));
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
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
    }
}
