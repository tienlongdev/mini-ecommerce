# Database Design

## PostgreSQL tables

### orders
- id
- customer_id
- total_amount
- business_status
- saga_status
- payment_scenario
- created_at_utc
- updated_at_utc

### order_items
- id
- order_id
- product_id
- product_name
- unit_price
- quantity
- line_total

### outbox_messages
- id
- aggregate_type
- aggregate_id
- event_name
- payload
- status
- created_at_utc
- published_at_utc

### inventory_products
- product_id
- sku
- available_quantity
- reserved_quantity
- updated_at_utc

### inventory_reservations
- id
- order_id
- product_id
- quantity
- status
- created_at_utc
- updated_at_utc

### payment_transactions
- id
- order_id
- amount
- status
- reason
- created_at_utc
- updated_at_utc

## MongoDB collections
- order_timelines
- integration_event_logs
- audit_entries

## Redis keys
- idem:order:create:{key}
- consumer:processed:{messageId}
- lock:order:{orderId}
