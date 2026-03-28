namespace OrderService.Domain;

/// <summary>
/// Internal saga state — tracks where in the orchestration workflow the order currently is.
/// Terminal states: Completed, Cancelled, Failed.
/// </summary>
public enum SagaStatus
{
    Created,
    InventoryReservationPending,
    InventoryReserved,
    InventoryReservationFailed,
    PaymentPending,
    PaymentCompleted,
    PaymentFailed,
    Compensating,
    InventoryReleasePending,
    InventoryReleased,
    Completed,
    Cancelled,
    Failed
}
