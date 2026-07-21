using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;
using MedAvail.Common;
using MedAvail.Common.Models;
using MedAvail.Common.Repositories;

namespace MedAvail.DataAccess.Ado
{
    /// <summary>
    /// ADO.NET access to container via the createcontainer / modifycontainer
    /// stored procedures. Both procs are PostgreSQL PROCEDURES with an INOUT
    /// REFCURSOR parameter; they must be called with CALL inside a transaction,
    /// then the cursor is fetched to obtain the result set.
    /// </summary>
    public sealed class AdoContainerRepository : AdoRepositoryBase, IContainerRepository
    {
        public AdoContainerRepository(IConnectionStringProvider connections)
            : base(connections, MedAvailDatabase.PackageManagement) { }

        public ContainerDto CreateContainer(int shape, decimal length, decimal width, decimal height,
            string changedBy, int? containerType = null, string? description = null)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL createcontainer(@p_shape, @p_length, @p_width, @p_height, @p_changed_by, " +
                "@p_container_type, @p_description, @p_changed_on, @p_result_cursor)";
            cmd.Parameters.Add(Param("@p_shape", NpgsqlDbType.Integer, shape));
            cmd.Parameters.Add(Param("@p_length", NpgsqlDbType.Numeric, length));
            cmd.Parameters.Add(Param("@p_width", NpgsqlDbType.Numeric, width));
            cmd.Parameters.Add(Param("@p_height", NpgsqlDbType.Numeric, height));
            cmd.Parameters.Add(Param("@p_changed_by", NpgsqlDbType.Text, changedBy));
            cmd.Parameters.Add(Param("@p_container_type", NpgsqlDbType.Integer, (object?)containerType));
            cmd.Parameters.Add(Param("@p_description", NpgsqlDbType.Text, (object?)description));
            cmd.Parameters.Add(Param("@p_changed_on", NpgsqlDbType.Timestamp, null));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
            using var reader = fetchCmd.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException("createcontainer returned no row.");
            var result = MapFromResult(reader);
            tx.Commit();
            return result;
        }

        public ContainerDto ModifyContainer(string containerId, int shape, decimal length, decimal width,
            decimal height, string changedBy, int? containerType = null, string? description = null)
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "CALL modifycontainer(@p_container_id, @p_shape, @p_length, @p_width, @p_height, " +
                "@p_changed_by, @p_container_type, @p_description, @p_changed_on, @p_result_cursor)";
            cmd.Parameters.Add(Param("@p_container_id", NpgsqlDbType.Varchar, containerId));
            cmd.Parameters.Add(Param("@p_shape", NpgsqlDbType.Integer, shape));
            cmd.Parameters.Add(Param("@p_length", NpgsqlDbType.Numeric, length));
            cmd.Parameters.Add(Param("@p_width", NpgsqlDbType.Numeric, width));
            cmd.Parameters.Add(Param("@p_height", NpgsqlDbType.Numeric, height));
            cmd.Parameters.Add(Param("@p_changed_by", NpgsqlDbType.Text, changedBy));
            cmd.Parameters.Add(Param("@p_container_type", NpgsqlDbType.Integer, (object?)containerType));
            cmd.Parameters.Add(Param("@p_description", NpgsqlDbType.Text, (object?)description));
            cmd.Parameters.Add(Param("@p_changed_on", NpgsqlDbType.Timestamp, null));
            cmd.Parameters.Add(new NpgsqlParameter("@p_result_cursor", NpgsqlDbType.Refcursor) { Value = "result_cursor" });
            cmd.ExecuteNonQuery();

            using var fetchCmd = conn.CreateCommand();
            fetchCmd.Transaction = tx;
            fetchCmd.CommandText = "FETCH ALL IN \"result_cursor\"";
            using var reader = fetchCmd.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException("modifycontainer returned no row.");
            var result = MapFromContainerTable(reader);
            tx.Commit();
            return result;
        }

        public ContainerDto? GetById(string containerId)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT container_id, description, shape, length, width, height, " +
                "package_definition_type_id, changed_by, changed_on " +
                "FROM container WHERE container_id = @id;";
            cmd.Parameters.Add(Param("@id", NpgsqlDbType.Text, containerId));
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapFromContainerTable(reader) : null;
        }

        public int Delete(string containerId)
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM container WHERE container_id = @id;";
            cmd.Parameters.Add(Param("@id", NpgsqlDbType.Text, containerId));
            return cmd.ExecuteNonQuery();
        }

        public int? GetAnyShapeId()
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT shape_id FROM lookup_package_shape ORDER BY shape_id LIMIT 1;";
            var result = cmd.ExecuteScalar();
            return result is null or DBNull ? null : Convert.ToInt32(result);
        }

        // createcontainer SELECTs from its inserted table variable (column set
        // matches the container table, in declared order).
        private static ContainerDto MapFromResult(NpgsqlDataReader r) => ReadByName(r);

        // modifycontainer / GetById SELECT from the container table.
        private static ContainerDto MapFromContainerTable(NpgsqlDataReader r) => ReadByName(r);

        private static ContainerDto ReadByName(NpgsqlDataReader r)
        {
            return new ContainerDto
            {
                ContainerId = GetString(r, "container_id"),
                Description = GetNullableStringByName(r, "description"),
                Shape = GetInt(r, "shape"),
                Length = GetDecimal(r, "length"),
                Width = GetDecimal(r, "width"),
                Height = GetDecimal(r, "height"),
                PackageDefinitionTypeId = GetInt(r, "package_definition_type_id"),
                ChangedBy = GetNullableStringByName(r, "changed_by"),
                ChangedOn = HasColumn(r, "changed_on") && !r.IsDBNull(r.GetOrdinal("changed_on"))
                    ? r.GetDateTime(r.GetOrdinal("changed_on"))
                    : default
            };
        }

        private static bool HasColumn(NpgsqlDataReader r, string name)
        {
            for (var i = 0; i < r.FieldCount; i++)
                if (string.Equals(r.GetName(i), name, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static string GetString(NpgsqlDataReader r, string name)
        {
            var o = r.GetOrdinal(name);
            return r.IsDBNull(o) ? string.Empty : r.GetValue(o).ToString() ?? string.Empty;
        }

        private static string? GetNullableStringByName(NpgsqlDataReader r, string name)
        {
            if (!HasColumn(r, name)) return null;
            var o = r.GetOrdinal(name);
            return r.IsDBNull(o) ? null : r.GetValue(o).ToString();
        }

        private static int GetInt(NpgsqlDataReader r, string name)
        {
            var o = r.GetOrdinal(name);
            return r.IsDBNull(o) ? 0 : Convert.ToInt32(r.GetValue(o));
        }

        private static decimal GetDecimal(NpgsqlDataReader r, string name)
        {
            var o = r.GetOrdinal(name);
            return r.IsDBNull(o) ? 0m : Convert.ToDecimal(r.GetValue(o));
        }
    }
}
