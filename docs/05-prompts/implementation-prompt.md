# Implementation Prompt

Read these files first and treat them as source of truth:

1. docs/00-product/product-requirements.md
2. docs/01-architecture/architecture-overview.md
3. docs/02-domain/saga-state-machine.md
4. docs/03-design/technical-design.md
5. docs/03-design/database-design.md
6. docs/04-delivery/tasks.md
7. .ai/rules/engineering-rules.md
8. .ai/rules/coding-rules.md
9. .ai/rules/saga-rules.md

Implementation rules:
- Implement only MVP scope
- Follow tasks.md in order
- Generate code file by file
- Keep saga orchestration in Order Service
- Persist both business status and saga status
- Use PostgreSQL for transactional state
- Use MongoDB for timeline/audit
- Use Redis for idempotency/duplicate protection
- Use RabbitMQ for integration events
- Prefer MassTransit for speed of delivery
