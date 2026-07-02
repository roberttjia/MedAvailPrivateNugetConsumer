using Npgsql;
using Microsoft.Extensions.Configuration;
using MedAvail.Common;

namespace MedAvail.TestRunner.Configuration;

/// <summary>
/// Builds per-database PostgreSQL connection strings from configuration.
/// Values resolve through: appsettings.json -> user-secrets -> environment variables.
/// </summary>
public sealed class ConfigurationConnectionStringProvider : IConnectionStringProvider
{
    private readonly IConfiguration _config;

    public ConfigurationConnectionStringProvider(IConfiguration config) => _config = config;

    public string GetConnectionString(MedAvailDatabase database)
    {
        var sql = _config.GetSection("Sql");

        var host = Require(sql, "Server");
        var userId = Require(sql, "UserId");
        var password = Require(sql, "Password");
        var port = sql.GetValue<int?>("Port") ?? 5432;

        var databaseName = sql.GetSection("Databases")[database.ToString()]
            ?? throw new InvalidOperationException(
                $"No database name configured for Sql:Databases:{database}.");

        // Read optional SearchPath per database
        var searchPath = sql.GetSection("SearchPaths")[database.ToString()];

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = databaseName,
            Username = userId,
            Password = password,
            SslMode = SslMode.Prefer,
            TrustServerCertificate = true,
            Timeout = 15
        };

        if (!string.IsNullOrWhiteSpace(searchPath))
            builder.SearchPath = searchPath;

        return builder.ConnectionString;
    }

    private static string Require(IConfigurationSection section, string key)
    {
        var value = section[key];
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("__", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Sql:{key} is not configured. Set it via user-secrets or environment " +
                $"variable (placeholder value '{value}' is not usable).");
        }
        return value;
    }
}
