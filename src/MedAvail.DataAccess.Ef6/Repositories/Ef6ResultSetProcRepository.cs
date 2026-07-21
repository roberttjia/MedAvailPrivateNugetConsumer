using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Npgsql;
using MedAvail.Common;

namespace MedAvail.DataAccess.Ef6.Repositories
{
    /// <summary>
    /// EF6 invocation of the result-set-returning proc
    /// medavaildb_dbo.generatemockpackagemovementxml (MedAvailDB / Core).
    /// The PostgreSQL procedure uses an INOUT REFCURSOR parameter, so we must
    /// CALL the procedure inside a transaction and then FETCH from the cursor.
    /// </summary>
    public sealed class Ef6ResultSetProcRepository
    {
        private readonly Ef6ContextFactory _factory;

        public Ef6ResultSetProcRepository(Ef6ContextFactory factory) => _factory = factory;

        public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
            int packagesPerLoadSlot = 1)
        {
            using var ctx = _factory.CreateCore();
            var rows = new List<string>();

            using (var tx = ctx.Database.BeginTransaction())
            {
                try
                {
                    ctx.Database.ExecuteSqlCommand(
                        "CALL medavaildb_dbo.generatemockpackagemovementxml(p_medcenterserialnumber => @p0, p_numberofpackagesperloadslot => @p1, p_result_cursor => 'result_cursor')",
                        new NpgsqlParameter("@p0", NpgsqlTypes.NpgsqlDbType.Citext) { Value = medCenterSerialNumber },
                        new NpgsqlParameter("@p1", packagesPerLoadSlot));

                    rows = ctx.Database
                        .SqlQuery<string>("FETCH ALL FROM \"result_cursor\"")
                        .ToList();

                    tx.Commit();
                }
                catch { tx.Rollback(); throw; }
            }

            return new StoredProcResultInfo
            {
                ReturnedResultSet = true,
                FieldCount = 1,
                RowCount = rows.Count
            };
        }
    }
}
