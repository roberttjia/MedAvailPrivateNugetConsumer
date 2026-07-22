using System.Collections.Generic;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;

namespace MedAvail.DataAccess.EfCore.Repositories;

/// <summary>
/// EF Core invocation of the result-set-returning proc
/// medavaildb_dbo.generatemockpackagemovementxml (MedAvailDB / Core).
/// The PostgreSQL procedure uses an INOUT REFCURSOR parameter; the method
/// opens a transaction on the DbContext's underlying connection, CALLs the
/// procedure, then FETCHes ALL rows from the cursor.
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
        if (conn.State != ConnectionState.Open)
            conn.Open();

        using var tx = conn.BeginTransaction();

        using var cmd = new NpgsqlCommand(
            "CALL medavaildb_dbo.generatemockpackagemovementxml(" +
            "@p_medcenterserialnumber, @p_numberofpackagesperloadslot, @p_result_cursor)",
            conn, tx);

        // p_medcenterserialnumber is CITEXT — must bind as Citext, not Text
        cmd.Parameters.Add(new NpgsqlParameter("@p_medcenterserialnumber", NpgsqlDbType.Citext)
            { Value = medCenterSerialNumber });
        cmd.Parameters.Add(new NpgsqlParameter("@p_numberofpackagesperloadslot", NpgsqlDbType.Integer)
            { Value = packagesPerLoadSlot });
        cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor)
        {
            Direction = ParameterDirection.InputOutput,
            Value = "result_cursor"
        });

        cmd.ExecuteNonQuery();

        var cursorName = (string)cmd.Parameters["@p_result_cursor"].Value!;
        using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\"", conn, tx);
        using var reader = fetchCmd.ExecuteReader();

        var rowCount = 0;
        var fieldCount = reader.FieldCount;
        while (reader.Read()) rowCount++;

        tx.Commit();

        return new StoredProcResultInfo
        {
            ReturnedResultSet = true,
            FieldCount = fieldCount,
            RowCount = rowCount
        };
    }
}
