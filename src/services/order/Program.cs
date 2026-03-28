using BuildingBlocks.Extensions;
using BuildingBlocks.Observability;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using OrderService.Consumers;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;
using OrderService.Saga;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Host.UseStructuredLogging();

// ── OpenAPI + Controllers ─────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ── PostgreSQL ────────────────────────────────────────────────────────────────
var pgConnStr = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(pgConnStr));

// ── Redis idempotency ─────────────────────────────────────────────────────────
builder.Services.AddRedisIdempotency(
    builder.Configuration.GetConnectionString("Redis")!);

// ── MongoDB ───────────────────────────────────────────────────────────────────
builder.Services.Configure<MongoOptions>(
    builder.Configuration.GetSection(MongoOptions.SectionName));

var mongoConnStr = builder.Configuration[$"{MongoOptions.SectionName}:ConnectionString"]!;
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnStr));
builder.Services.AddSingleton<IOrderTimelineRepository, OrderTimelineRepository>();

// ── Saga orchestrator ─────────────────────────────────────────────────────────
builder.Services.AddScoped<OrderSagaOrchestrator>();

// ── MassTransit / RabbitMQ ────────────────────────────────────────────────────
var rabbitMqHost = builder.Configuration["RabbitMq:Host"]!;
var rabbitMqUser = builder.Configuration["RabbitMq:Username"]!;
var rabbitMqPass = builder.Configuration["RabbitMq:Password"]!;

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<InventoryReservedConsumer>();
    x.AddConsumer<InventoryReservationFailedConsumer>();
    x.AddConsumer<PaymentCompletedConsumer>();
    x.AddConsumer<PaymentFailedConsumer>();
    x.AddConsumer<InventoryReleasedConsumer>();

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
    .AddNpgSql(pgConnStr, name: "postgres")
    .AddMongoDb(sp => sp.GetRequiredService<IMongoClient>(), name: "mongodb");

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Schema ensure ─────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCorrelationId();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
