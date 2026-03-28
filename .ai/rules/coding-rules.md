# Coding Rules

## General
- Use clean, explicit naming
- Avoid magic strings
- Prefer readable code over clever code
- Keep code demo-friendly and easy to extend

## .NET conventions
- Use nullable reference types
- Use async/await consistently
- Use DI for infrastructure concerns
- Use strongly typed options
- Return ProblemDetails for errors

## API
- All public APIs must have request/response DTOs
- Support Idempotency-Key on create order endpoint
- Keep endpoint design simple and explicit

## Messaging
- Event names must be versioned
- Consumers must be idempotent
- Include CorrelationId and CausationId in metadata
- Do not publish integration events directly from controller without durable persistence

## Persistence
- PostgreSQL for transactional state
- MongoDB for timeline/audit/read model
- Redis for idempotency/cache/duplicate-processing protection

## Testing
- At least one integration test for happy path
- At least one integration test for payment-failed compensation path
