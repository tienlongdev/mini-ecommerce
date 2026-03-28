# Product Requirements

## Objective
Deliver a mini ecommerce MVP that supports one complete order flow for demo and technical validation.

## Primary business flow
1. User creates an order
2. System validates requested items
3. Inventory is reserved
4. Payment is processed
5. Order is completed if all steps succeed
6. If reservation fails, order is cancelled
7. If payment fails after reservation, system compensates by releasing inventory and cancelling order

## In scope
- Product creation/query
- Order creation/query
- Inventory reserve/release
- Payment success/failure simulation
- Saga state tracking
- Event timeline

## Out of scope
- Shipment
- Coupon
- User profile
- Search
- Multi-warehouse
- Real payment gateway integration

## Success criteria
- Can run locally with Docker Compose
- Can test happy path and failure path
- Can observe saga state transitions
- Can inspect order timeline
