# SupplierService – Integration Guide

Runs on `http://localhost:5253` (Scalar: `/scalar/v1`). Database: `AgriConnect_SupplierDb`.
Region matching is by **exact district name** (25 districts, see `GET /api/suppliers/districts`).

## Flow
1. **Farmer → Supplier**: `POST /api/integration/supply-requests` (new request) – suppliers serving that district see it.
2. Supplier submits `POST /api/quotations` → **Supplier → Officer**: `POST {Officer}/api/verifications/by-request/{sourceRequestId}/quotations`
   (`sourceQuotationId` = Supplier's `Quotation.Id`). If the officer has no request yet (404) the quote is marked `Failed`; use `POST /api/quotations/{id}/resend`.
3. Officer approves → Farmer compares approved quotes, picks one.
4. **Farmer → Supplier**: `POST /api/integration/orders` with `sourceQuotationId` (= `Quotation.Id`). Stock is deducted, request closed, other quotes cancelled.
5. Supplier updates `PUT /api/orders/{id}/status` → **Supplier → Farmer**: `PATCH {Farmer}/api/orders/{sourceOrderId}/delivery-status` (only Dispatched→InTransit and Delivered are sent; other statuses are skipped because FarmerService rejects them).

## Endpoints Farmer must call (header `X-Api-Key: <SupplierService:ServiceKey>`)

### POST /api/integration/supply-requests  (201 new, 200 if already received)
```json
{ "sourceRequestId": 12, "referenceNumber": "SR-2026-0012", "farmerName": "K. Perera",
  "region": "Gampaha", "itemName": "Urea fertilizer", "quantity": 200, "unit": "kg",
  "deliveryLocation": "Minuwangoda", "preferredDeliveryDate": "2026-12-05T00:00:00Z" }
```
### POST /api/integration/orders  (201 new, 200 if already received; 409 if out of stock / quote not open)
```json
{ "sourceOrderId": 7, "sourceQuotationId": 3 }
```
### POST /api/integration/orders/{sourceOrderId}/cancel
```json
{ "reason": "Farmer cancelled" }
```

## Endpoint Farmer must expose (Supplier calls it, header `X-Api-Key: <ExternalServices:FarmerService:ApiKey>`)
`PATCH /api/orders/{sourceOrderId}/delivery-status` body `{status:1|2, notes, deliveredAt}` (path configurable in `ExternalServices:FarmerService:DeliveryStatusPath`)
```json
{ "sourceOrderId": 7, "supplierId": 2, "supplierName": "GreenGrow Ltd",
  "status": "Dispatched", "note": "Left depot 8am", "updatedAt": "2026-12-03T08:00:00Z" }
```
Status values: `Confirmed`, `Processing`, `Dispatched`, `Delivered`, `Cancelled`.

## Config keys
| Key | Meaning |
|---|---|
| `Jwt:Key` | secret, ≥32 chars (user-secrets) |
| `SupplierService:ServiceKey` | key Farmer sends to Supplier |
| `ExternalServices:OfficerService:ApiKey` | must equal Officer's `OfficerService:ServiceKey` |
| `ExternalServices:FarmerService:ApiKey` | key Farmer expects from Supplier |


## FarmerService-format endpoints (added for the Farmer team's service)
Header `X-Api-Key: <SupplierService:ServiceKey>`:
- `POST /api/supply-requests/incoming` – Farmer's `SupplierNewRequestPayload`
- `POST /api/orders/incoming` – Farmer's `SupplierOrderPayload` (`orderId`, `sourceQuotationId`)
- `POST /api/orders/{orderId}/cancelled` – farmer cancelled; stock returned
