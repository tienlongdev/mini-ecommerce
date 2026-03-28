# Saga Rules

## Pattern
- Use Saga orchestration for MVP
- Order Service is the orchestrator

## Mandatory saga states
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

## Compensation rules
- If inventory reservation fails -> cancel order directly
- If payment fails after inventory reserved -> release inventory then cancel order

## State management
- Store business order status explicitly
- Store saga status explicitly
- Persist state transitions for audit/timeline

## Reliability
- Duplicate events must be safely ignored
- State transition must validate current state
- Terminal states cannot transition further
