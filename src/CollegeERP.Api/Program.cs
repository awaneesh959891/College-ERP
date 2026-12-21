using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Api.ExceptionHandling;
using CollegeERP.Api.Filters;
using CollegeERP.Api.Hubs;
using CollegeERP.Api.Middleware;
using CollegeERP.Api.Services;
using CollegeERP.Application;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Infrastructure;
using CollegeERP.Infrastructure.Configuration;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Persistence.Seeding;
using CollegeERP.Infrastructure.Tenancy.Services;
using CollegeERP.ServiceDefaults;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithThreadId(),
        preserveStaticLogger: true);

    builder.AddServiceDefaults();

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);

    builder.Services.AddSignalR();
    builder.Services.AddSingleton<NotificationStreamBus>();
    builder.Services.AddSingleton<IRealTimeNotificationPublisher, SignalRRealTimeNotificationPublisher>();

    builder.Services.Configure<ApiBehaviorOptions>(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });

    builder.Services.AddControllers(options =>
        {
            options.Filters.Add<CsrfValidationFilter>();
            options.Filters.Add<ValidationActionFilter>();
        })
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

    builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = ApiVersionReader.Combine(
                new UrlSegmentApiVersionReader(),
                new HeaderApiVersionReader("X-Api-Version"));
        })
        .AddMvc()
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

    builder.Services.AddOpenApi("v1");
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = "X-CSRF-TOKEN";
        options.Cookie.Name = "CollegeERP.Antiforgery";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

    var authBuilder = builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
            options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
        })
        .AddCookie(IdentityConstants.ApplicationScheme, options =>
        {
            options.Cookie.Name = "CollegeERP.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(24);
            options.Events = new CookieAuthenticationEvents
            {
                OnRedirectToLogin = ctx => WriteAuthProblemAsync(ctx.HttpContext, StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication is required.", "unauthorized"),
                OnRedirectToAccessDenied = ctx => WriteAuthProblemAsync(ctx.HttpContext, StatusCodes.Status403Forbidden, "Forbidden", "You do not have permission to perform this action.", "forbidden"),
                OnValidatePrincipal = ValidateActiveSessionAsync
            };
        })
        .AddCookie(IdentityConstants.TwoFactorUserIdScheme, options =>
        {
            options.Cookie.Name = "CollegeERP.MfaChallenge";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        })
        .AddCookie(IdentityConstants.ExternalScheme, options =>
        {
            options.Cookie.Name = "CollegeERP.External";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        });

    var oidcOptions = builder.Configuration.GetSection(OidcOptions.SectionName).Get<OidcOptions>();
    if (oidcOptions?.Providers is { Count: > 0 })
    {
        foreach (var provider in oidcOptions.Providers.Where(p =>
                     p.Enabled &&
                     !string.IsNullOrWhiteSpace(p.Scheme) &&
                     !string.IsNullOrWhiteSpace(p.Authority) &&
                     !string.IsNullOrWhiteSpace(p.ClientId)))
        {
            authBuilder.AddOpenIdConnect(provider.Scheme, provider.DisplayName, options =>
            {
                options.Authority = provider.Authority;
                options.ClientId = provider.ClientId;
                options.ClientSecret = provider.ClientSecret;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.SaveTokens = false;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.Scope.Add("email");
                options.Scope.Add("profile");
            });
        }
    }

    builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
    builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
    builder.Services.AddAuthorization();

    var authPermitLimit = Math.Max(5, builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 15));
    var authWindowSeconds = Math.Max(10, builder.Configuration.GetValue("RateLimiting:AuthWindowSeconds", 60));
    var apiPermitLimit = Math.Max(20, builder.Configuration.GetValue("RateLimiting:ApiPermitLimit", 120));
    var apiWindowSeconds = Math.Max(10, builder.Configuration.GetValue("RateLimiting:ApiWindowSeconds", 60));

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            await WriteAuthProblemAsync(
                context.HttpContext,
                StatusCodes.Status429TooManyRequests,
                "Too Many Requests",
                "Rate limit exceeded. Please wait briefly before retrying.",
                "rate_limit_exceeded",
                cancellationToken);
        };

        options.AddPolicy("auth-strict", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = authPermitLimit,
                    Window = TimeSpan.FromSeconds(authWindowSeconds),
                    QueueLimit = 0
                }));

        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = apiPermitLimit,
                    Window = TimeSpan.FromSeconds(apiWindowSeconds),
                    QueueLimit = 0
                }));
    });

    var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>()
                      ?? new CorsOptions();

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DefaultCorsPolicy", policy =>
        {
            if (corsOptions.AllowedOrigins.Length > 0)
            {
                policy.WithOrigins(corsOptions.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();

                if (corsOptions.AllowCredentials)
                {
                    policy.AllowCredentials();
                }
            }
            else if (builder.Environment.IsDevelopment())
            {
                policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            }
        });
    });

    var app = builder.Build();

    var dbOptions = builder.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
        if (dbOptions?.AutoMigrateOnStartup == true && dbContext.Database.IsSqlServer())
        {
            await dbContext.Database.MigrateAsync();
        }

        var canConnect = false;
        try
        {
            using var probeCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            canConnect = dbContext.Database.IsSqlServer() && await dbContext.Database.CanConnectAsync(probeCts.Token);
        }
        catch (OperationCanceledException)
        {
            Log.Warning("Skipped startup database seed because SQL Server connectivity probe timed out.");
        }

        if (canConnect)
        {
            try
            {
                using var seedCts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                var seeder = scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>();
                await seeder.SeedAsync(seedCts.Token);

                var tenancySeeder = scope.ServiceProvider.GetRequiredService<TenancyDatabaseSeeder>();
                await tenancySeeder.SeedAsync(seedCts.Token);

                if (app.Environment.IsDevelopment() && builder.Configuration.GetValue("DemoData:Enabled", false))
                {
                    using var demoCts = new CancellationTokenSource(TimeSpan.FromSeconds(90));
                    var demoSeeder = scope.ServiceProvider.GetRequiredService<DemoDataDatabaseSeeder>();
                    await demoSeeder.SeedAsync(demoCts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                Log.Warning("Startup database seed timed out after 45 seconds.");
            }
        }
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseExceptionHandler();
    app.UseSerilogRequestLogging();

    if (!app.Environment.IsDevelopment() && app.Configuration.GetValue("HttpsRedirection:Enabled", true))
    {
        app.UseHttpsRedirection();
    }

    app.UseCors("DefaultCorsPolicy");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseMiddleware<MaintenanceModeMiddleware>();

    app.MapDefaultEndpoints();

    var openApiEnabled = app.Environment.IsDevelopment()
                         || app.Configuration.GetValue("OpenApi:Enabled", false);
    if (openApiEnabled)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.Title = "CollegeERP Platform API";
            options.Theme = ScalarTheme.BluePlanet;
        });
    }

    app.MapControllers();
    app.MapHub<NotificationHub>("/hubs/notifications");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "CollegeERP.Api terminated unexpectedly.");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

static async Task ValidateActiveSessionAsync(CookieValidatePrincipalContext context)
{
    var sidRaw = context.Principal?.FindFirstValue(IdentityHelpers.SessionIdClaim);
    var userIdRaw = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(sidRaw, out var sessionId) || !Guid.TryParse(userIdRaw, out var userId))
    {
        context.RejectPrincipal();
        return;
    }

    var dbContext = context.HttpContext.RequestServices.GetRequiredService<CollegeErpDbContext>();
    var dateTime = context.HttpContext.RequestServices.GetRequiredService<IDateTimeProvider>();
    var now = dateTime.UtcNow;

    var session = await dbContext.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);
    if (session is null || !session.IsActive(now))
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return;
    }

    var user = await dbContext.Users.AsNoTracking()
        .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive && !u.IsDeleted);

    if (user is null || (user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd.Value > now))
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return;
    }

    if (user.TenantId.HasValue)
    {
        var collegeActive = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(c =>
                c.Id == user.TenantId.Value &&
                !c.IsDeleted &&
                (c.Status == CollegeERP.Domain.Tenancy.CollegeStatus.Active ||
                 c.Status == CollegeERP.Domain.Tenancy.CollegeStatus.Onboarding));

        if (!collegeActive)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }
    }

    if (now - session.LastActivityAtUtc > TimeSpan.FromMinutes(1))
    {
        session.Touch(now);
        await dbContext.SaveChangesAsync();
    }
}

static async Task WriteAuthProblemAsync(
    HttpContext httpContext,
    int statusCode,
    string title,
    string detail,
    string errorCode,
    CancellationToken cancellationToken = default)
{
    if (httpContext.Response.HasStarted)
    {
        return;
    }

    httpContext.Response.StatusCode = statusCode;
    var problemDetailsService = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
    var problemDetails = new ProblemDetails
    {
        Status = statusCode,
        Title = title,
        Detail = detail,
        Type = $"https://httpstatuses.com/{statusCode}",
        Instance = httpContext.Request.Path
    };
    problemDetails.Extensions["errorCode"] = errorCode;
    problemDetails.Extensions["correlationId"] = httpContext.Items[CorrelationIdMiddleware.ItemKey]?.ToString()
                                                 ?? httpContext.TraceIdentifier;

    await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
    {
        HttpContext = httpContext,
        ProblemDetails = problemDetails
    });
}

public partial class Program;
