# Tasks

## Phase 1 - Solution bootstrap
- [ ] Create solution structure
- [ ] Add docker-compose for postgres, mongodb, redis, rabbitmq
- [ ] Add base web api template for all services

## Phase 2 - Shared infrastructure
- [ ] Add correlation id middleware
- [ ] Add common message envelope
- [ ] Add outbox abstraction
- [ ] Add health checks
- [ ] Add structured logging

## Phase 3 - Catalog Service
- [ ] Create product entity
- [ ] Create product endpoints
- [ ] Seed sample products

## Phase 4 - Order Service
- [ ] Create order aggregate
- [ ] Create create-order endpoint
- [ ] Persist business status and saga status
- [ ] Write order.created.v1 to outbox
- [ ] Implement saga orchestrator handlers

## Phase 5 - Inventory Service
- [ ] Create stock entity
- [ ] Implement reserve inventory consumer
- [ ] Implement release inventory consumer
- [ ] Publish reservation result events

## Phase 6 - Payment Service
- [ ] Create payment transaction entity
- [ ] Implement payment requested consumer
- [ ] Simulate payment success/failure
- [ ] Publish payment result events

## Phase 7 - Read model and audit
- [ ] Write order timeline to MongoDB
- [ ] Expose order detail with timeline endpoint

## Phase 8 - Tests
- [ ] Happy path integration test
- [ ] Reservation failed integration test
- [ ] Payment failed compensation integration test

## Definition of done
- [ ] docker compose up runs successfully
- [ ] create order happy path works
- [ ] payment fail compensation works
- [ ] order status visible via API
- [ ] saga transitions logged
