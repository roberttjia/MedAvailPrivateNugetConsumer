using System.Data;
using Npgsql;
using NpgsqlTypes;
using Microsoft.EntityFrameworkCore;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the result-set-returning proc
/// GenerateMockPackageMovementXML (MedAvailDB / Core). The PostgreSQL procedure
/// uses a REFCURSOR OUT parameter; results are fetched via FETCH ALL inside a
/// transaction on the underlying NpgsqlConnection.
///
/// The NpgsqlConnection and NpgsqlTransaction are managed directly (rather than
/// via ctx.Database.BeginTransaction / GetDbTransaction) to avoid the EF Core
/// IDbContextTransaction wrapper, which does not expose the underlying
/// NpgsqlTransaction in a way that NpgsqlCommand.Transaction accepts.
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
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();
        using var tx = conn.BeginTransaction();

        using var cmd = new NpgsqlCommand("GenerateMockPackageMovementXML", conn, tx);
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.Add(new NpgsqlParameter("MedCenterSerialNumber", NpgsqlDbType.Text)
            { Value = medCenterSerialNumber });
        cmd.Parameters.Add(new NpgsqlParameter("NumberOfPackagesPerLoadSlot", NpgsqlDbType.Integer)
            { Value = packagesPerLoadSlot });
        cmd.Parameters.Add(new NpgsqlParameter("ref", NpgsqlDbType.Refcursor)
            { Direction = ParameterDirection.InputOutput, Value = "ref" });
        cmd.ExecuteNonQuery();

        using var fetchCmd = new NpgsqlCommand("FETCH ALL FROM ref", conn, tx);
        using var reader = fetchCmd.ExecuteReader();
        var info = new StoredProcResultInfo
        {
            ReturnedResultSet = true,
            FieldCount = reader.FieldCount
        };
        while (reader.Read()) info.RowCount++;

        tx.Commit();
        return info;
    }
}
