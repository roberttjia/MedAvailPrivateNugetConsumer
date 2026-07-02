using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of GenerateMockPackageMovementXML (MedAvailDB / Core).
/// In PostgreSQL this is a PROCEDURE with a REFCURSOR OUT parameter; we open
/// a raw NpgsqlConnection via the EF Core DbContext, call the procedure inside
/// a transaction, then FETCH ALL from the returned cursor.
/// </summary>
public sealed class EfCoreResultSetProcRepository
{
    private readonly EfCoreContextFactory _factory;

    public EfCoreResultSetProcRepository(EfCoreContextFactory factory) => _factory = factory;

    public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
        int packagesPerLoadSlot = 1)
    {
        using var ctx = _factory.CreateCore();
        ctx.Database.OpenConnection();
        using var tx = ctx.Database.BeginTransaction();
        var npgsqlConn = (NpgsqlConnection)ctx.Database.GetDbConnection();

        // Call the procedure with INOUT refcursor
        using var callCmd = npgsqlConn.CreateCommand();
        callCmd.CommandText = "CALL \"GenerateMockPackageMovementXML\"(@p0, @p1, @cursor)";
        callCmd.Parameters.AddWithValue("@p0", medCenterSerialNumber);
        callCmd.Parameters.AddWithValue("@p1", packagesPerLoadSlot);
        callCmd.Parameters.Add(new NpgsqlParameter("@cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
        callCmd.ExecuteNonQuery();

        // Fetch from the cursor
        using var fetchCmd = npgsqlConn.CreateCommand();
        fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
        using var reader = fetchCmd.ExecuteReader();
        int rowCount = 0;
        int fieldCount = reader.FieldCount;
        while (reader.Read()) rowCount++;

        tx.Commit();

        return new StoredProcResultInfo
        {
            ReturnedResultSet = true,
            FieldCount = fieldCount >= 1 ? fieldCount : 1,
            RowCount = rowCount
        };
    }
}
