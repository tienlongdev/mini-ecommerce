using BuildingBlocks.Idempotency;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Domain;
using OrderService.Infrastructure.Mongo;
using OrderService.Persistence;
using OrderService.Saga;

namespace OrderService.Controllers;

// ---------------------------------------------------------------------------
// Request / Response DTOs
// ---------------------------------------------------------------------------

public record CreateOrderItemRequest(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

public record CreateOrderRequest(
    Guid CustomerId,
    List<CreateOrderItemRequest> Items,
    PaymentScenario PaymentScenario = PaymentScenario.Success);

public record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public record TimelineEntryResponse(
    string EventName,
    string SagaStatus,
    string BusinessStatus,
    DateTime OccurredAtUtc,
    string? Details);

public record OrderResponse(
    Guid Id,
    Guid CustomerId,
    decimal TotalAmount,
    string BusinessStatus,
    string SagaStatus,
    string PaymentScenario,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    List<OrderItemResponse> Items,
    List<TimelineEntryResponse>? Timeline);

// ---------------------------------------------------------------------------
// Controller
// ---------------------------------------------------------------------------

[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly OrderDbContext _db;
    private readonly OrderSagaOrchestrator _saga;
    private readonly IOrderTimelineRepository _timeline;
    private readonly IIdempotencyService _idempotency;

    public OrdersController(
        OrderDbContext db,
        OrderSagaOrchestrator saga,
        IOrderTimelineRepository timeline,
        IIdempotencyService idempotency)
    {
        _db = db;
        _saga = saga;
        _timeline = timeline;
        _idempotency = idempotency;
    }

    // POST /api/orders
    // Idempotency-Key header used as dedup key.
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var dedupeKey = $"idem:order:create:{idempotencyKey ?? Guid.NewGuid().ToString()}";

        if (await _idempotency.HasBeenProcessedAsync(dedupeKey, ct))
            return Conflict(new { message = "Duplicate request. Order already being processed." });

        var order = Order.Create(
            request.CustomerId,
            request.Items.Select(i => (i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)),
            request.PaymentScenario);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        await _saga.StartAsync(order, ct);

        await _idempotency.MarkAsProcessedAsync(dedupeKey, cancellationToken: ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToResponse(order, null));
    }

    // GET /api/orders/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order is null)
            return NotFound();

        var timelineDoc = await _timeline.GetTimelineAsync(id, ct);

        List<TimelineEntryResponse>? timeline = timelineDoc?.Entries
            .Select(e => new TimelineEntryResponse(
                e.EventName,
                e.SagaStatus,
                e.BusinessStatus,
                e.OccurredAtUtc,
                e.Details))
            .ToList();

        return Ok(ToResponse(order, timeline));
    }

    // ---------------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------------

    private static OrderResponse ToResponse(Order order, List<TimelineEntryResponse>? timeline) =>
        new(
            order.Id,
            order.CustomerId,
            order.TotalAmount,
            order.BusinessStatus.ToString(),
            order.SagaStatus.ToString(),
            order.PaymentScenario.ToString(),
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            order.Items.Select(i => new OrderItemResponse(
                i.Id, i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal)).ToList(),
            timeline);
}
