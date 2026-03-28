# MiniEcommerce Saga Microservices (.NET 10)

## Overview
This project is a **mini ecommerce microservice system** built for:
- Learning microservices
- Practicing Saga pattern
- Testing distributed workflows

## Tech Stack
- .NET 10
- ASP.NET Core Web API
- RabbitMQ (MassTransit)
- PostgreSQL
- MongoDB
- Redis
- Docker Compose

## Architecture
- Microservices (Catalog, Order, Inventory, Payment)
- Saga orchestration (Order Service)
- Event-driven communication via RabbitMQ
- Outbox pattern for reliability

## Services
- Gateway
- Catalog Service
- Order Service (Saga orchestrator)
- Inventory Service
- Payment Service

## Running locally

### Start infrastructure
```bash
docker compose up -d

---

# ✅ 5. (Khuyến nghị mạnh) tạo `.editorconfig`

```bash
cat > .editorconfig <<'EOF'
root = true

[*]
indent_style = space
indent_size = 2
charset = utf-8
end_of_line = lf
insert_final_newline = true
trim_trailing_whitespace = true

[*.cs]
indent_size = 4
dotnet_sort_system_directives_first = true

dotnet_style_qualification_for_field = false:suggestion
dotnet_style_qualification_for_property = false:suggestion
dotnet_style_qualification_for_method = false:suggestion
dotnet_style_qualification_for_event = false:suggestion
