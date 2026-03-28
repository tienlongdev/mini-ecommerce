# Saga State Machine

## Pattern
Saga Orchestration

## Business order statuses
- Pending
- Confirmed
- Cancelled
- Failed

## Saga statuses
- Created
- InventoryReservationPending
- InventoryReserved
- InventoryReservationFailed
- PaymentPending
- PaymentCompleted
- PaymentFailed
- Compensating
- InventoryReleasePending
- InventoryReleased
- Completed
- Cancelled
- Failed

## State transitions

| Current State | Event / Command | Next State | Action |
|---|---|---|---|
| Created | OrderCreated | InventoryReservationPending | Publish inventory reservation request |
| InventoryReservationPending | InventoryReserved | PaymentPending | Publish payment request |
| InventoryReservationPending | InventoryReservationFailed | Cancelled | Mark order cancelled |
| PaymentPending | PaymentCompleted | Completed | Mark order confirmed/completed |
| PaymentPending | PaymentFailed | Compensating | Publish inventory release request |
| Compensating | InventoryReleased | Cancelled | Mark order cancelled |
| Compensating | InventoryReleaseFailed | Failed | Mark order failed and require manual action |

## Compensation policy
- Reservation failed: no compensation required
- Payment failed after reservation: release reserved stock

## Invariants
- Completed is terminal
- Cancelled is terminal
- Failed is terminal
- No transition allowed from terminal states

## Idempotency rules
- Same event processed multiple times must not duplicate state transition
- Each consumer must validate current state before applying transition
