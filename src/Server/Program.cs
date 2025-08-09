using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Server.Infrastructure;
using Server.Features.Auth;
using Server.Features.Todos;
using ZiggyCreatures.Caching.Fusion;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddRateLimiter(o =>
{
    o.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });
});

builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("AuthGetCache", AuthenticatedGetPolicy.Instance);
});

// Database (Aspire-aware if you run AppHost)
var postgresConn = config.GetConnectionString("Default")
                 ?? config.GetConnectionString("postgresdb");

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(postgresConn ?? "Host=localhost;Port=5432;Database=starterdb;Username=postgres;Password=postgres"));

// JWT Auth (read token from HttpOnly cookie)
var jwtKey = config["Jwt:Key"] ?? "dev_super_long_secret_key_change_me_now";
var jwtIssuer = config["Jwt:Issuer"] ?? "StarterApi";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (ctx.Request.Cookies.TryGetValue("access_token", out var cookieToken))
                    ctx.Token = cookieToken;
                return Task.CompletedTask;
            }
        };
        o.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromSeconds(5)
        };
    });

builder.Services.AddAuthorization();

// Redis (optional, via Aspire)
var redisConn = config.GetConnectionString("cache");
IConnectionMultiplexer? redisMux = null;
if (!string.IsNullOrWhiteSpace(redisConn))
{
    redisMux = await ConnectionMultiplexer.ConnectAsync(redisConn);
}

// FusionCache
builder.Services.AddFusionCache()
    .WithDefaultEntryOptions(new FusionCacheEntryOptions
    {
        Duration = TimeSpan.FromSeconds(30),
        JitterMaxDuration = TimeSpan.FromSeconds(3),
        EnableFailSafe = true,
        FailSafeMaxDuration = TimeSpan.FromMinutes(2)
    })
    .TryWithDistributedCache(redisMux is not null
        ? new Microsoft.Extensions.Caching.StackExchangeRedis.RedisCache(
            new Microsoft.Extensions.Caching.StackExchangeRedis.RedisCacheOptions { Configuration = redisConn })
        : null)
    .TryWithBackplane(redisMux is not null
        ? new ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis.FusionCacheRedisBackplane(
            new ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis.FusionCacheRedisBackplaneOptions
            {
                ConnectionMultiplexerFactory = () => redisMux!
            })
        : null);

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("dev", p => p
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("dev");
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async ctx =>
    {
        ctx.Response.ContentType = "application/problem+json";
        var problem = Results.Problem(statusCode: 500, title: "An unexpected error occurred.");
        await problem.ExecuteAsync(ctx);
    });
});

app.UseRateLimiter();

// CSRF for state-changing requests
app.UseSpaCsrfProtection();

app.UseAuthentication();
app.UseAuthorization();

app.UseOutputCache();

app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api").RequireRateLimiting("fixed");
api.MapGroup("/v1").UseAuthApi(signingKey, jwtIssuer).MapTodosApi();

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
