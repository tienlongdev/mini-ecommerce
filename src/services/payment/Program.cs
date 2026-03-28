using BuildingBlocks.Extensions;
using BuildingBlocks.Observability;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using PaymentService.Consumers;
using PaymentService.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ─────────────────────────────────────────────────────────────────
builder.Host.UseStructuredLogging();

// ── OpenAPI ───────────────────────────────────────────────────────────────────
builder.Services.AddOpenApi();

// ── PostgreSQL ────────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<PaymentDbContext>(options =>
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
    x.AddConsumer<PaymentRequestedConsumer>();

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

// ── Schema migration ─────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCorrelationId();
app.MapHealthChecks("/health");

app.Run();
