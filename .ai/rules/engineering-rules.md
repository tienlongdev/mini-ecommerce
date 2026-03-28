# Engineering Rules

## Goal
Build a mini ecommerce microservice MVP for one end-to-end order flow.

## Mandatory stack
- .NET 10
- ASP.NET Core Web API
- RabbitMQ
- Redis
- PostgreSQL
- MongoDB
- Docker Compose
- Swagger
- Structured logging with correlation id

## Architecture constraints
- Must use microservices
- Keep service count minimal for MVP
- Async communication via RabbitMQ for saga flow
- Order flow state must be managed using Saga Pattern
- Prefer orchestration-first for MVP
- No over-engineering

## Delivery constraints
- Generate docs first
- Then generate tasks
- Then generate code
- No code generation before technical-design.md and tasks.md exist

## Reliability constraints
- Idempotency required for command/event handling
- Retry policy required for message consumers
- Health checks required
- Correlation ID required across requests/events
- Use outbox pattern for critical event publishing
