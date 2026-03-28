# Architecture Overview

## Architecture style
Pragmatic microservices for MVP with asynchronous saga orchestration.

## Services
- Gateway: external entrypoint
- Catalog Service: product management/query
- Order Service: order creation, order state, saga orchestration
- Inventory Service: reserve and release stock
- Payment Service: simulate payment processing

## Communication

### Synchronous
- Gateway -> Catalog Service
- Gateway -> Order Service

### Asynchronous
- Order Service -> RabbitMQ -> Inventory Service
- Inventory Service -> RabbitMQ -> Order Service
- Order Service -> RabbitMQ -> Payment Service
- Payment Service -> RabbitMQ -> Order Service
- Order Service -> RabbitMQ -> Inventory Service for compensation

## Storage strategy
- PostgreSQL: transactional state
- MongoDB: order timeline, audit log, read model
- Redis: idempotency, short-lived cache, duplicate-processing protection

## Why orchestration
For MVP, orchestration keeps the workflow explicit, simpler to debug, and easier to demo.
