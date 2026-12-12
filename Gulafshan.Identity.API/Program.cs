using Microsoft.AspNetCore.HttpOverrides;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.API.Middleware;
using Gulafshan.Identity.Application;
using Gulafshan.Identity.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration));

    builder.Services
        .AddApplicationServices()
        .AddInfrastructureServices(builder.Configuration)
        .AddApiServices();

    builder.Services.AddOpenApi();

    // nginx (reverse proxy) ortida: asl sxema (https) va mijoz IP'sini X-Forwarded-* dan olamiz.
    // API konteyneri tashqariga port ochmaydi, faqat ichki docker tarmog'idagi nginx orqali kiriladi.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    const string corsPolicy = "WebApp";
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200", "https://localhost:4200"];
    builder.Services.AddCors(options =>
        options.AddPolicy(corsPolicy, policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()));

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        await app.ApplyMigrationsAsync();
        await app.SeedRolesAsync();
    }
    else
    {
        try
        {
            await app.ApplyMigrationsAsync();
            await app.SeedRolesAsync();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Database is not available. Skipping migrations and seeding.");
        }
    }

    app.UseForwardedHeaders();
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseCors(corsPolicy);
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference(opt =>
        {
            opt.Title = "Gulafshan Identity API";
            opt.Theme = ScalarTheme.DeepSpace;
        });
    }

    app.MapRegisteredEndpoints();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}

// Exposes Program to integration test WebApplicationFactory
public partial class Program { }
