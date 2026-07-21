using Npgsql;
using Microsoft.Extensions.Configuration;
using MedAvail.Common;

namespace MedAvail.TestRunner.Configuration;

public sealed class ConfigurationConnectionStringProvider : IConnectionStringProvider
{
    private readonly IConfiguration _config;

    public ConfigurationConnectionStringProvider(IConfiguration config) => _config = config;

    public string GetConnectionString(MedAvailDatabase database)
    {
        var pg = _config.GetSection("Postgresql");

        var host = Require(pg, "Host");
        var userId = Require(pg, "UserId");
        var password = Require(pg, "Password");
        var port = pg.GetValue<int?>("Port") ?? 5432;

        var databaseName = pg.GetSection("Databases")[database.ToString()]
            ?? throw new InvalidOperationException(
                $"No database name configured for Postgresql:Databases:{database}.");

        var searchPath = pg.GetSection("SearchPaths")[database.ToString()];

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = databaseName,
            Username = userId,
            Password = password,
            CommandTimeout = 15
        };

        if (!string.IsNullOrEmpty(searchPath))
            builder.SearchPath = searchPath;

        return builder.ConnectionString;
    }

    private static string Require(IConfigurationSection section, string key)
    {
        var value = section[key];
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("__", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Postgresql:{key} is not configured. Set it via user-secrets or environment " +
                $"variable (placeholder value '{value}' is not usable).");
        }
        return value;
    }
}
