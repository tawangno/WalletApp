using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Threading.RateLimiting;
using WalletApp.API.Extensions;
using WalletApp.API.Middleware;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration)
           .WriteTo.Console(outputTemplate:
               "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}"));

    builder.Services.AddControllers()
        .AddJsonOptions(opt =>
            opt.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddApplicationServices();
    builder.Services.AddDatabase(builder.Configuration);
    builder.Services.AddRedis(builder.Configuration);
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddSwaggerWithAuth();

    builder.Services.AddRateLimiter(opt =>
    {
        // Global fixed window — broad DoS protection
        opt.AddFixedWindowLimiter("fixed", limiter =>
        {
            limiter.PermitLimit = builder.Configuration.GetValue("RateLimit:RequestsPerMinute", 60);
            limiter.Window = TimeSpan.FromMinutes(1);
            limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        // Per-IP sliding window — prevents a single client from starving others
        opt.AddSlidingWindowLimiter("per-ip", limiter =>
        {
            limiter.PermitLimit = builder.Configuration.GetValue("RateLimit:PerIpRequestsPerMinute", 30);
            limiter.Window = TimeSpan.FromMinutes(1);
            limiter.SegmentsPerWindow = 6;
            limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        });

        opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    });

    var rawOrigins = builder.Configuration["AllowedOrigins"];
    var allowedOrigins = string.IsNullOrWhiteSpace(rawOrigins)
        ? ["http://localhost:3000"]
        : rawOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(o => o.TrimEnd('/'))
                    .ToArray();
    Log.Information("CORS allowed origins: {Origins}", string.Join(", ", allowedOrigins));

    var app = builder.Build();

    // Trust the reverse proxy (Render, Azure, etc.) for HTTPS and client IP
    app.UseForwardedHeaders(new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
    });

    // Manual CORS — bypasses ASP.NET Core CORS infrastructure to avoid .NET 10 routing pipeline conflicts
    app.Use(async (context, next) =>
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) &&
            allowedOrigins.Any(o => string.Equals(o, origin, StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.Headers["Access-Control-Allow-Origin"] = origin;
            context.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, PATCH, DELETE, OPTIONS";
            context.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization, X-Idempotency-Key, X-Correlation-ID";
            context.Response.Headers["Vary"] = "Origin";
        }

        if (HttpMethods.IsOptions(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        await next(context);
    });

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(opt => opt.SwaggerEndpoint("/swagger/v1/swagger.json", "Wallet App v1"));
        app.UseHttpsRedirection();
    }

    app.MapGet("/health", async (WalletApp.API.Data.AppDbContext db, StackExchange.Redis.IConnectionMultiplexer redis) =>
    {
        var dbOk = await db.Database.CanConnectAsync();
        var redisOk = redis.IsConnected;
        var healthy = dbOk && redisOk;
        var result = new
        {
            status = healthy ? "healthy" : "degraded",
            timestamp = DateTime.UtcNow,
            checks = new { database = dbOk ? "ok" : "fail", redis = redisOk ? "ok" : "fail" }
        };
        return healthy ? Results.Ok(result) : Results.Json(result, statusCode: 503);
    }).AllowAnonymous();

    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    // Auto-run migrations on startup — advisory lock ensures only one instance migrates at a time
    // pg_advisory_lock(42) blocks until acquired; released automatically when the connection closes
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<WalletApp.API.Data.AppDbContext>();
        await db.Database.OpenConnectionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(42)");
            db.Database.Migrate();
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(42)");
            await db.Database.CloseConnectionAsync();
        }
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
