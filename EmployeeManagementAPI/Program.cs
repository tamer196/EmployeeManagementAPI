using System.Text.Json.Serialization;
using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository;
using EmployeeManagement.DataAccess.Repository.IRepository;
using EmployeeManagement.DataAccess.Seed;
using EmployeeManagementAPI;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Formatting.Compact;

// "dotnet EmployeeManagementAPI.dll --healthcheck" is the container HEALTHCHECK (the runtime image has no curl).
if (args.Contains("--healthcheck"))
{
    return await HealthProbe.RunAsync();
}

var builder = WebApplication.CreateBuilder(args);

// Structured JSON logs on stdout; the trace id of the request is part of every event.
builder.Host.UseSerilog((context, services, logger) => logger
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console(new CompactJsonFormatter()));

builder.Services.AddControllers(options =>
{
    // JSON only: keeps text/plain and text/json out of the API contract.
    options.OutputFormatters.RemoveType<Microsoft.AspNetCore.Mvc.Formatters.StringOutputFormatter>();
    foreach (var formatter in options.OutputFormatters.OfType<Microsoft.AspNetCore.Mvc.Formatters.SystemTextJsonOutputFormatter>())
    {
        formatter.SupportedMediaTypes.Remove("text/json");
    }

    foreach (var formatter in options.InputFormatters.OfType<Microsoft.AspNetCore.Mvc.Formatters.SystemTextJsonInputFormatter>())
    {
        formatter.SupportedMediaTypes.Remove("text/json");
    }
}).AddJsonOptions(options => options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict);

// Strict numbers on both serializers (MVC and the OpenAPI generator): ids and ints are integers, never strings.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<ApiInfoTransformer>());

// All configuration comes from the environment (ConnectionStrings__Default, Cors__AllowedOrigins, ...).
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is not configured. Set the ConnectionStrings__Default environment variable (see .env.example).");
}

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<DatabaseInitializer>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("database", tags: ["ready"]);

// Browser access only from the configured origins (comma-separated); none by default.
var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader();
    }
}));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync(
        migrate: app.Configuration.GetValue<bool>("Database:MigrateOnStart"),
        seedSampleData: app.Configuration.GetValue<bool>("Seed:SampleData"),
        maxAttempts: app.Configuration.GetValue("Database:StartupAttempts", 8),
        cancellationToken: app.Lifetime.ApplicationStopping);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseCors();
app.UseAuthorization();

// The document is served as JSON (/openapi/v1.json) and YAML (/openapi/v1.yaml, the committed contract format).
app.MapOpenApi();
app.MapOpenApi("/openapi/{documentName}.yaml");
app.MapControllers();

// Liveness: the process answers. Readiness (and /health): the database answers.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
var ready = new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") };
app.MapHealthChecks("/health/ready", ready);
app.MapHealthChecks("/health", ready);

await app.RunAsync();
return 0;

// Needed by WebApplicationFactory in the integration tests.
public partial class Program;
