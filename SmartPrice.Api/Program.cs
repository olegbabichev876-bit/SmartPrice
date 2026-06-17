using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Quartz;
using StackExchange.Redis;
using SmartPrice.Api.Application.Scheduler;
using SmartPrice.Api.Application.Services;
using SmartPrice.Api.Hubs;
using SmartPrice.Api.Infrastructure.Kafka;
using SmartPrice.Api.Infrastructure.Parsers;
using SmartPrice.Api.Infrastructure.Persistence;
using SmartPrice.Api.Infrastructure.Redis;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ── Database ────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(cfg.GetConnectionString("Postgres")));

// ── Redis ────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(cfg["Redis:ConnectionString"] ?? "localhost:6379"));
builder.Services.AddScoped<RedisCacheService>();

// ── Kafka ────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<KafkaProducer>();
builder.Services.AddHostedService<PriceResultsConsumer>();

// ── Parsers ──────────────────────────────────────────────────────────────────
// OnlinerParser and VekParser are handled by dedicated microservices via Kafka
builder.Services.AddScoped<IStoreParser, KufarParser>();

// ── Application services ─────────────────────────────────────────────────────
builder.Services.AddScoped<ParserDispatchService>();
builder.Services.AddScoped<IngestorService>();
builder.Services.AddHttpClient<ProductMatchingService>(client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/124.0");
    client.Timeout = TimeSpan.FromSeconds(8);
});
builder.Services.AddScoped<AuthService>();

// ── Quartz scheduler ─────────────────────────────────────────────────────────
builder.Services.AddQuartz(q =>
{
    q.AddJob<ParseJob>(ParseJob.Key, j => j.StoreDurably());
    q.AddTrigger(t => t
        .ForJob(ParseJob.Key)
        .WithIdentity("parse-trigger")
        .WithCronSchedule(cfg["Scheduler:ParseCron"] ?? "0 */15 * * * ?") // every 15 min
        .StartNow());
});
builder.Services.AddQuartzHostedService(opt => opt.WaitForJobsToComplete = true);

// ── Auth ──────────────────────────────────────────────────────────────────────
var jwtSecret = cfg["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret is not configured");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = cfg["Jwt:Issuer"],
            ValidAudience            = cfg["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        // Read JWT from HttpOnly cookie (primary) or query string (SignalR WS fallback)
        opt.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (ctx.Request.Cookies.TryGetValue("sp_jwt", out var cookieToken))
                {
                    ctx.Token = cookieToken;
                    return Task.CompletedTask;
                }
                var qs = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(qs) &&
                    ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    ctx.Token = qs;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// ── SignalR ───────────────────────────────────────────────────────────────────
builder.Services.AddSignalR();

// ── Web ───────────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddCors(opt => opt.AddDefaultPolicy(p =>
    p.WithOrigins(cfg["Cors:AllowedOrigin"] ?? "http://localhost:5173")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials())); // required for SignalR

var app = builder.Build();

// ── Auto-migrate on startup ────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var dbCtx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbCtx.Database.MigrateAsync();
    await DbSeeder.SeedAsync(dbCtx);
}

// ── Pipeline ──────────────────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<PriceHub>("/hubs/price");

app.Run();
