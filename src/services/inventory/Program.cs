using BuildingBlocks.Extensions;
using BuildingBlocks.Observability;
using InventoryService.Consumers;
using InventoryService.Infrastructure;
using InventoryService.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ─────────────────────────────────────────────────────────────────
builder.Host.UseStructuredLogging();

// ── OpenAPI ───────────────────────────────────────────────────────────────────
builder.Services.AddOpenApi();

// ── PostgreSQL ────────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(connectionString));

// ── Redis idempotency ──────────────────────────────────────────────────────────
builder.Services.AddRedisIdempotency(
    builder.Configuration.GetConnectionString("Redis")!);

// ── MassTransit / RabbitMQ ─────────────────────────────────────────────────────────
var rabbitMqHost = builder.Configuration["RabbitMq:Host"]!;
var rabbitMqUser = builder.Configuration["RabbitMq:Username"]!;
var rabbitMqPass = builder.Configuration["RabbitMq:Password"]!;

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ReserveInventoryConsumer>();
    x.AddConsumer<ReleaseInventoryConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(rabbitMqHost, "/", h =>
        {
            h.Username(rabbitMqUser);
            h.Password(rabbitMqPass);
        });

        cfg.ConfigureEndpoints(ctx);
    });
});

// ── Health checks ─────────────────────────────────────────────────────────────
builder.Services
    .AddHealthChecks()
    .AddNpgSql(connectionString, name: "postgres");

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Schema + seed ──────────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await db.Database.EnsureCreatedAsync();
    await InventorySeeder.SeedAsync(db);
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCorrelationId();
app.MapHealthChecks("/health");

app.Run();
