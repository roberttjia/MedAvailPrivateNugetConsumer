using System.Data;
using Npgsql;
using NpgsqlTypes;
using Microsoft.EntityFrameworkCore;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the result-set-returning proc
/// generatemockpackagemovementxml (MedAvailDB / Core). The PostgreSQL target is
/// a PROCEDURE with INOUT REFCURSOR p_result_cursor, so SqlQueryRaw does not
/// work. Uses ADO.NET CALL + FETCH inside a transaction via the EF Core connection.
/// </summary>
public sealed class EfCoreResultSetProcRepository
{
    private readonly EfCoreContextFactory _factory;

    public EfCoreResultSetProcRepository(EfCoreContextFactory factory) => _factory = factory;

    public StoredProcResultInfo GenerateMockPackageMovement(string medCenterSerialNumber,
        int packagesPerLoadSlot = 1)
    {
        using var ctx = _factory.CreateCore();
        var conn = (NpgsqlConnection)ctx.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) conn.Open();
        using var tx = conn.BeginTransaction();
        using var callCmd = conn.CreateCommand();
        callCmd.Transaction = tx;
        callCmd.CommandText = "CALL generatemockpackagemovementxml(@p0, @p1, @p_result_cursor)";
        callCmd.Parameters.Add(new NpgsqlParameter("@p0", NpgsqlTypes.NpgsqlDbType.Citext) { Value = medCenterSerialNumber });
        callCmd.Parameters.Add(new NpgsqlParameter("@p1", packagesPerLoadSlot));
        callCmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
        callCmd.ExecuteNonQuery();
        using var fetchCmd = conn.CreateCommand();
        fetchCmd.Transaction = tx;
        fetchCmd.CommandText = "FETCH ALL FROM result_cursor";
        using var reader = fetchCmd.ExecuteReader();
        var info = new StoredProcResultInfo { ReturnedResultSet = true, FieldCount = reader.FieldCount, RowCount = 0 };
        while (reader.Read()) info.RowCount++;
        tx.Commit();
        return info;
    }
}
