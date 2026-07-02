using System.Linq;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the result-set-returning proc
/// GenerateMockPackageMovementXML (MedAvailDB / Core). EF Core 8 runs a
/// result-returning proc via Database.SqlQueryRaw&lt;T&gt;; the proc returns a
/// single (XML) column, so we read it as string?.
/// </summary>
public sealed class EfCoreResultSetProcRepository
{
    private readonly EfCoreContextFactory _factory;

    public EfCoreResultSetProcRepository(EfCoreContextFactory factory) => _factory = factory;

    public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
        int packagesPerLoadSlot = 1)
    {
        using var ctx = _factory.CreateCore();

        // Call the PostgreSQL function; the single FOR XML column comes back as the query value.
        var rows = ctx.Database
            .SqlQueryRaw<string?>(
                "SELECT * FROM GenerateMockPackageMovementXML(@p0, @p1)",
                new NpgsqlParameter("@p0", medCenterSerialNumber),
                new NpgsqlParameter("@p1", packagesPerLoadSlot))
            .ToList();

        return new StoredProcResultInfo
        {
            ReturnedResultSet = true,
            FieldCount = 1,            // single FOR XML column
            RowCount = rows.Count
        };
    }
}
