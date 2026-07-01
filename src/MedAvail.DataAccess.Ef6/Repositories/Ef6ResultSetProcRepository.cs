using System.Data;
using System.Data.Common;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the result-set-returning proc
    /// GenerateMockPackageMovementXML (MedAvailDB / Core). The PostgreSQL procedure
    /// uses a REFCURSOR OUT parameter; results are fetched via FETCH ALL inside a
    /// transaction on the underlying NpgsqlConnection.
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
            if (conn.State != ConnectionState.Open)
                conn.Open();

            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "GenerateMockPackageMovementXML";
            cmd.Transaction = tx;
            cmd.Parameters.Add(new NpgsqlParameter("@medcenterserialnumber", NpgsqlDbType.Text)
                { Value = medCenterSerialNumber });
            cmd.Parameters.Add(new NpgsqlParameter("@numberofpackagesperlotslot", NpgsqlDbType.Integer)
                { Value = packagesPerLoadSlot });
            cmd.Parameters.Add(new NpgsqlParameter("ref", NpgsqlDbType.Refcursor)
            {
                Direction = ParameterDirection.InputOutput,
                Value = "ref"
            });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL FROM ref";

            var rowCount = 0;
            var fieldCount = 0;
            using (var reader = fetchCmd.ExecuteReader())
            {
                fieldCount = reader.FieldCount;
                while (reader.Read()) rowCount++;
            }

            tx.Commit();

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = fieldCount,
                RowCount = rowCount
            };
        }
    }
}
