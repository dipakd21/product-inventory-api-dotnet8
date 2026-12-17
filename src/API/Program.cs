using System.Security.Authentication;
using API.Extensions;
using Application;
using Infrastructure;
using Infrastructure.Logging;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseStructuredLogging();

builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureHttpsDefaults(httpsOptions =>
    {
        httpsOptions.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
    });
});

builder.Services
    .AddApplicationServices()
    .AddInfrastructureServices(builder.Configuration)
    .AddApiServices(builder.Configuration);

var app = builder.Build();

app.UseSerilogRequestLogging();
await app.InitializeDatabaseAsync();
app.UseApiPipeline();

app.Run();

/// <summary>
/// Partial Program entry point exposed for WebApplicationFactory integration tests.
/// </summary>
public partial class Program
{
}
