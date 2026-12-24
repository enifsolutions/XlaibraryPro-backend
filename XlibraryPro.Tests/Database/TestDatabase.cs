using System.Data;
using Microsoft.Extensions.Configuration;
using Npgsql;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Tests.Database;

/// <summary>
/// Connection to the migrated test database. The connection string comes from the
/// XLIB_TEST_DB environment variable (CI) or the ConnectionStrings:TestConnection user secret.
/// </summary>
public sealed class TestDatabase : IConnectionFactory
{
    public string ConnectionString { get; }

    public TestDatabase()
    {
        var value = Environment.GetEnvironmentVariable("XLIB_TEST_DB")
            ?? new ConfigurationBuilder().AddUserSecrets<TestDatabase>().Build()
                .GetConnectionString("TestConnection")
            ?? throw new InvalidOperationException(
                "No test database. Set XLIB_TEST_DB or the ConnectionStrings:TestConnection user secret.");

        var parsed = new NpgsqlConnectionStringBuilder(value);
        if (parsed.Database != "lms_test" || parsed.Host is not ("localhost" or "127.0.0.1"))
            throw new InvalidOperationException("Database tests only run against lms_test on this machine.");

        ConnectionString = value;
        DapperConfiguration.Apply();
    }

    public IDbConnection CreateConnection() => new NpgsqlConnection(ConnectionString);

    public async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..10]}";
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<TestDatabase>
{
    public const string Name = "Database";
}
