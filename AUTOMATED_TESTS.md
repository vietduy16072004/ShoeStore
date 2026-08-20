# Shoe Store Automated Testing Guide

## Scope

The repository contains automated tests for all locally testable core business areas. The suite is split into backend unit tests, backend relational integration tests, and frontend behavior tests.

```text
source code/
|-- BEShoe/Tests/
|   |-- BEShoe.UnitTests/
|   `-- BEShoe.IntegrationTests/Features/<Feature>/
|-- FEShoe/src/tests/Features/<Feature>/<Subfunction>/
`-- run-tests.ps1
```

## Functional Matrix

| Business area | Backend verification | Frontend verification |
|---|---|---|
| Authentication and profile | Register/login, JWT claims, disabled users, forgot/change password, profile update | Session normalization, storage, logout cleanup |
| Roles and permissions | Role constraints, permission assignment, protected controllers | Permission filtering and protected admin routes |
| Product catalog | Product/Brand/Category/Size/Variant/ProductDetail CRUD and constraints; public filters | Catalog mapping, ProductCard interactions, currency input |
| Discounts and vouchers | Events, voucher calculation, assignment, usage, visibility, email boundary | Event mapping and checkout storage behavior |
| Cart and checkout | Cart merge/stock rules, COD, Buy Now, guest orders, VNPay success/cancel rollback | Buy Now persistence and VNPay redirect recovery |
| Orders and shipping | Ownership, history, statuses, cancellation rollback, shipment tracking | API/session primitives used by customer routes |
| Comments and chat | Comments/replies/unread state; chat ownership, session state, escalation | User-specific chat storage and authorization routing |
| Returns and warranty | Eligibility, time windows, quantity reservation, review, cancellation, policy snapshots | Status/resolution/replacement mapping |
| Reports | Month/quarter metrics, status distribution, top products, recent orders, Excel | Permission routing and report API request behavior |

## One-command Verification

From the repository root:

```powershell
.\run-tests.ps1
```

Include ESLint when performing a code-quality audit:

```powershell
.\run-tests.ps1 -IncludeLint
```

The default command runs:

1. all backend unit and integration tests
2. all frontend Vitest tests
3. the production frontend build

## Current Baseline

| Suite | Result |
|---|---:|
| Backend unit | 59 passed |
| Backend integration | 109 passed |
| Frontend | 31 passed |
| Total | 199 passed |
| Frontend production build | Passed |

The backend total is 168 test cases. Integration coverage uses isolated SQLite in-memory databases and includes feature suites for Auth, Brand, Catalog, Category, Chat, DiscountEvent, Order, Product, ProductComment, ProductDetail, Report, Return, Role, Shipment, Size, User, Variant, Voucher, and Warranty, plus the Cart, Checkout, and Shipment service workflows.

## External Acceptance Boundaries

The deterministic suite deliberately does not execute live third-party systems. A release acceptance run should additionally verify:

- Google OAuth login with an approved redirect URI
- Gmail SMTP delivery with a valid app password
- GHN province/district/ward lookup, fee calculation, and shipment creation
- VNPay sandbox success, cancellation, signature validation, and callback idempotency
- Gemini response generation, rate limits, and SignalR delivery
- uploaded image persistence and static-file access in the deployed environment

These checks cannot be made stable inside the default test suite because they depend on credentials, remote sandboxes, quotas, and network availability.

## Known Tooling Notes

- The backend currently targets .NET 6, which produces an end-of-support warning with the installed SDK.
- Some `Microsoft.Extensions.*` 10.0 packages warn that they do not officially support `net6.0`.
- The frontend production build reports a large JavaScript chunk warning.
- ESLint currently reports pre-existing React hook warnings/errors in application components; lint is therefore optional in `run-tests.ps1` until those files are refactored.
- `npm audit` currently reports dependency advisories. Review upgrades separately instead of applying a forced update during a test-only change.
