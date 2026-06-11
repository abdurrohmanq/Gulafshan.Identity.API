using Gulafshan.Client;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Infrastructure.Authentication;
using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Infrastructure.Persistence;
using Gulafshan.Identity.Infrastructure.Services;
using Gulafshan.Identity.Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Gulafshan.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddIdentityCore(configuration)
            .AddJwtAuthentication(configuration)
            .AddServices()
            .AddGoogleAuth(configuration);

        return services;
    }

    private static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__ef_migrations_history", "identity");
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                }));

        return services;
    }

    private static IServiceCollection AddIdentityCore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;

                options.User.RequireUniqueEmail = false;
                options.SignIn.RequireConfirmedEmail = false;

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        return services;
    }

    private static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddSingleton<IRsaKeyProvider, RsaKeyProvider>();

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        // Use IConfigureNamedOptions so the configuration targets the "Bearer" scheme specifically.
        // AddOptions(...).Configure<TDep1, TDep2>() registers as an unnamed IConfigureOptions,
        // which would only run for Options.DefaultName — not for the named "Bearer" instance.
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>>(sp =>
        {
            var rsaProvider = sp.GetRequiredService<IRsaKeyProvider>();
            var jwtSettings = sp.GetRequiredService<IOptions<JwtSettings>>();
            return new ConfigureNamedOptions<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                opts =>
                {
                    opts.MapInboundClaims = false;
                    opts.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Value.Issuer,
                        ValidAudience = jwtSettings.Value.Audience,
                        IssuerSigningKey = rsaProvider.GetValidationKey(),
                        ClockSkew = TimeSpan.Zero,
                        // MapInboundClaims = false → JWT short-form names kept as-is ("sub", "role")
                        NameClaimType = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub,
                        RoleClaimType = "role"
                    };
                });
        });

        services.AddAuthorization();

        return services;
    }

    private static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IRefreshTokenCache, RefreshTokenCache>();
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();

        return services;
    }

    private static IServiceCollection AddGoogleAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<GoogleSettings>(configuration.GetSection(GoogleSettings.SectionName));
        return services;
    }
}
