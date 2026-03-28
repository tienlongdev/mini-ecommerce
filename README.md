Dưới đây là bản **README.md nâng cấp theo hướng professional + portfolio-ready**, rõ ràng kiến trúc, dễ đọc cho recruiter/dev khác:

---

# 🚀 Mini Ecommerce Saga Microservices (.NET)

## 📌 Overview

A **mini ecommerce system** built using **microservices architecture** to demonstrate:

* Saga pattern (distributed transaction management)
* Event-driven communication
* Real-world microservice design patterns

This project is intended for:

* Learning distributed systems
* Practicing backend architecture
* Demonstrating production-like patterns

---

## 🧱 Architecture

### High-level design

* Microservices-based architecture
* Event-driven communication via message broker
* Saga orchestration handled by Order Service
* Data consistency via Outbox pattern

### Services

| Service               | Responsibility                       |
| --------------------- | ------------------------------------ |
| **Gateway**           | Entry point (API Gateway)            |
| **Catalog Service**   | Product management                   |
| **Order Service**     | Order processing + Saga orchestrator |
| **Inventory Service** | Stock management                     |
| **Payment Service**   | Payment processing                   |

---

## ⚙️ Tech Stack

* **.NET 10 / ASP.NET Core**
* **MassTransit + RabbitMQ**
* **PostgreSQL** (relational data)
* **MongoDB** (document storage)
* **Redis** (caching)
* **Docker Compose** (local orchestration)

---

## 🔄 Saga Workflow (Order Flow)

1. Create Order
2. Reserve Inventory
3. Process Payment
4. Confirm Order

### Failure handling:

* Payment failed → rollback inventory
* Inventory failed → cancel order

---

## 📡 Communication

* **Message Broker**: RabbitMQ
* **Pattern**:

  * Publish/Subscribe
  * Asynchronous messaging
* **Reliability**:

  * Outbox pattern
  * Idempotent consumers

---

## 📁 Project Structure

```bash
src/
 ├── Gateway/
 ├── Services/
 │    ├── Catalog/
 │    ├── Order/
 │    ├── Inventory/
 │    └── Payment/
 ├── BuildingBlocks/
 │    ├── EventBus/
 │    ├── Contracts/
 │    └── SharedKernel/
```

---

## 🐳 Running Locally

### 1. Start infrastructure

```bash
docker compose up -d
```

### 2. Run services

```bash
dotnet run --project src/Services/Order
dotnet run --project src/Services/Catalog
...
```

---

## 🔐 Configuration

Each service uses:

* `appsettings.json`
* Environment variables (Docker-ready)

---

## 🧪 Testing (Optional)

> Add integration tests for:

* Saga flow
* Message publishing
* Failure scenarios

---

## 📈 Future Improvements

* API Gateway (YARP / Ocelot)
* Authentication (IdentityServer / JWT)
* Distributed tracing (OpenTelemetry + Jaeger)
* CI/CD pipeline
* Kubernetes deployment

---

## 🎯 Learning Outcomes

* Understand Saga pattern in practice
* Design event-driven microservices
* Handle distributed data consistency
* Work with message brokers (RabbitMQ)

---

## 📄 License

MIT (or your choice)

---

## 👨‍💻 Author

**tienlongdev**
