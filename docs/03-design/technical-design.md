# Technical Design

## Target solution
A minimal but production-minded microservice MVP for one order flow.

## Chosen framework/libraries
- ASP.NET Core Web API on .NET 10
- EF Core with PostgreSQL
- MassTransit with RabbitMQ
- StackExchange.Redis
- MongoDB.Driver
- Serilog
- Swagger / OpenAPI

## Service responsibilities

### Catalog Service
- Create product
- Query product

### Order Service
- Create order
- Persist order and saga state
- Publish integration events through outbox
- Orchestrate workflow state transitions
- Expose order query endpoint

### Inventory Service
- Reserve stock
- Release stock
- Publish inventory result events

### Payment Service
- Simulate payment success/failure
- Publish payment result events

## Reliability design
- Outbox mandatory in Order Service
- Consumers must be idempotent
- Retry policy on consumers
- Health checks for PostgreSQL, RabbitMQ, Redis, MongoDB

## Observability
- Correlation ID middleware
- Structured logs with orderId and sagaStatus
- Persist order timeline in MongoDB
