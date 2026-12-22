using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace EmployeeManagement.Tests;

/// <summary>
/// One SQL Server for the whole test run. Uses the server in TEST_SQLSERVER_CONNECTION when set
/// (compose.test.yaml), otherwise starts a SQL Server container with Testcontainers (CI).
/// Every test class gets its own throw-away database.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string Image = "mcr.microsoft.com/mssql/server:2022-CU20-ubuntu-22.04";
    private MsSqlContainer? _container;
    private string _serverConnection = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");
        if (!string.IsNullOrWhiteSpace(external))
        {
            _serverConnection = external;
            return;
        }

        _container = new MsSqlBuilder(Image).Build();
        await _container.StartAsync();
        _serverConnection = _container.GetConnectionString();
    }

    public string NewDatabaseConnectionString()
    {
        var builder = new SqlConnectionStringBuilder(_serverConnection)
        {
            InitialCatalog = $"emp_{Guid.NewGuid():N}",
            TrustServerCertificate = true,
            CommandTimeout = 180, // CREATE DATABASE is slow on a shared or USB disk
        };
        return builder.ConnectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

[CollectionDefinition("sql")]
public sealed class SqlCollection : ICollectionFixture<SqlServerFixture>;
