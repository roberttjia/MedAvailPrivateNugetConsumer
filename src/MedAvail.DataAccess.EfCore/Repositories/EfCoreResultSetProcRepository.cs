using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the result-set-returning proc
/// medavaildb_dbo.generatemockpackagemovementxml (MedAvailDB / Core).
/// The PostgreSQL procedure uses an INOUT REFCURSOR parameter, so we must
/// CALL the procedure inside a transaction and then FETCH from the cursor.
/// </summary>
public sealed class EfCoreResultSetProcRepository
{
    private readonly EfCoreContextFactory _factory;

    public EfCoreResultSetProcRepository(EfCoreContextFactory factory) => _factory = factory;

    public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
        int packagesPerLoadSlot = 1)
    {
        using var ctx = _factory.CreateCore();
        var rows = new List<string?>();

        // Must be in a transaction for REFCURSOR to work
        using var tx = ctx.Database.BeginTransaction();
        try
        {
            ctx.Database.ExecuteSqlRaw(
                "CALL medavaildb_dbo.generatemockpackagemovementxml(p_medcenterserialnumber => @p0, p_numberofpackagesperloadslot => @p1, p_result_cursor => 'result_cursor')",
                new NpgsqlParameter("@p0", NpgsqlDbType.Citext) { Value = medCenterSerialNumber },
                new NpgsqlParameter("@p1", NpgsqlDbType.Integer) { Value = packagesPerLoadSlot });

            rows = ctx.Database
                .SqlQueryRaw<string?>("FETCH ALL FROM \"result_cursor\"")
                .ToList();

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = 1, RowCount = rows.Count };
    }
}
