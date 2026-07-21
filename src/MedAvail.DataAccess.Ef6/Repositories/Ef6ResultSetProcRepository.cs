using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF Core invocation of the result-set-returning proc
    /// generatemockpackagemovementxml (MedAvailDB / Core). The proc is a PostgreSQL
    /// PROCEDURE with a REFCURSOR INOUT parameter; it must be called via CALL +
    /// FETCH inside a transaction.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            var conn = (NpgsqlConnection)ctx.Database.GetDbConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "CALL generatemockpackagemovementxml(@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)";
            cmd.Parameters.Add(new NpgsqlParameter("p_medcenterserialnumber", NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
            cmd.Parameters.Add(new NpgsqlParameter("p_numberofpackagesperloadslot", NpgsqlDbType.Integer) { Value = packagesPerLoadSlot });
            cmd.Parameters.Add(new NpgsqlParameter("p_result_cursor", NpgsqlDbType.Refcursor) { Direction = ParameterDirection.InputOutput, Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
            using var reader = fetchCmd.ExecuteReader();
            var info = new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = 1, RowCount = 0 };
            while (reader.Read()) info.RowCount++;
            reader.Close();
            tx.Commit();
            return info;
        }
    }
}
