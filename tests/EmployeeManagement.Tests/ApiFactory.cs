using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EmployeeManagement.Tests;

public sealed class ApiFactory(
    string? connectionString,
    bool migrate = false,
    bool seed = false,
    string? corsOrigins = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Database:MigrateOnStart", migrate.ToString());
        builder.UseSetting("Database:StartupAttempts", "1");
        builder.UseSetting("Seed:SampleData", seed.ToString());
        builder.UseSetting("Cors:AllowedOrigins", corsOrigins);
    }
}
