# BEShoe Automated Test Suite

## Purpose

This directory contains the automated regression suite for the backend. Tests are organized by business feature so a change to Product, Order, Voucher, Warranty, or another module can be verified independently.

The suite runs without the development SQL Server database and without live third-party credentials. Relational workflows use isolated SQLite in-memory databases; email, payment, AI, and carrier boundaries use mocks or deterministic fakes.

## Structure

```text
Tests/
|-- BEShoe.UnitTests/
|   |-- Authorization/       Permission attributes and controller conventions
|   |-- DTO/                 Request validation rules
|   |-- Services/            Isolated business decisions and mocked boundaries
|   `-- TestHelpers/         Reusable SQLite unit-test support
|-- BEShoe.IntegrationTests/
|   |-- Features/
|   |   |-- Auth/
|   |   |-- Brand/
|   |   |-- Catalog/
|   |   |-- Category/
|   |   |-- Chat/
|   |   |-- DiscountEvent/
|   |   |-- Order/
|   |   |-- Product/
|   |   |-- ProductComment/
|   |   |-- ProductDetail/
|   |   |-- Report/
|   |   |-- Return/
|   |   |-- Role/
|   |   |-- Shipment/
|   |   |-- Size/
|   |   |-- User/
|   |   |-- Variant/
|   |   |-- Voucher/
|   |   `-- Warranty/
|   |-- Services/            Existing cart, checkout, and shipment workflows
|   `-- TestInfrastructure/  Database lifecycle and deterministic data builders
`-- README.md
```

Each feature directory owns its scenarios. Test methods are named after the operation under test, such as `Create`, `Update`, `Delete`, `Search`, `ChangeStatus`, `Cancel`, or `ExportExcel`.

## Unit Coverage

| Area | Verified behavior |
|---|---|
| Authorization | Permission filter decisions and permission attributes applied to protected controllers. |
| Checkout DTO | Ten-digit phone validation and accepted Gmail address validation. |
| Authentication email | Temporary-password generation and rollback when email delivery fails. |
| Cart and checkout decisions | Availability mapping, valid checkout-line selection, negative stock rejection, and safe ProductDetail deletion errors. |
| Chat messaging | Real-time sender handling, escalation behavior, and admin takeover rules with mocked collaborators. |
| Pricing | Active event selection, best discount selection, and exclusion of invalid events. |
| Reporting | Period selection and report service boundary behavior. |
| User activation | Login rejection for disabled users and successful login after reactivation. |
| Voucher calculation | Percentage/fixed discount calculations, caps, ownership, and invalid percentages. |

## Integration Coverage

| Feature | Main scenarios |
|---|---|
| Auth | Register, duplicate identity rejection, JWT login claims, disabled account rejection, temporary password, profile update, and password change. |
| Brand, Category, Size, Variant | Create, update, duplicate validation, delete, and delete-while-in-use protection. |
| Product | Create, update, duplicate validation, search/filter, delete, and ProductDetail dependency protection. |
| ProductDetail | Create, update, zero stock, negative stock, duplicate configuration, and cart-reference deletion protection. |
| Catalog | Public product projection, search/filter, selling-state filtering, and active discount-event data. |
| Cart | Add, merge quantities, stock limits, and persisted cart state. |
| Checkout and VNPay | COD, guest Buy Now, cart checkout, inventory mutation, cart cleanup, VNPay cancellation rollback, and verified VNPay success. |
| DiscountEvent | Create, update, delete, date/discount constraints, and product assignment. |
| Voucher | Create/update normalization, duplicate codes, distribution, email boundary, public/user visibility, usage, delete, and deactivation behavior. |
| Order | Ownership, history filters, state transitions, delivered timestamp, cancellation stock restoration, and voucher reversal. |
| Shipment | List ordering, customer ownership, tracking, tracking-history ordering, and not-found behavior. |
| ProductComment | Create, reply, unread grouping, mark as read, delete, and invalid product checks. |
| Chat | Session reuse/new session, history authorization, admin session listing, and admin handling transition. |
| Role and User | Role CRUD constraints, permission assignments, system-role protection, user CRUD, role validation, and activation state. |
| Return | Eligibility window, quantity reservation, over-quantity rejection, review, cancellation, and reservation release. |
| Warranty | Global policy, order snapshot, expiry, request creation, review, cancellation, and quantity release. |
| Report | Monthly/quarterly summaries, status distribution, revenue series, top products, recent orders, and Excel export. |

The expanded regression set also verifies cross-feature rules that are easy to break during service refactoring:

- checkout changes inventory only for accepted order lines and restores state on rejected or cancelled VNPay flows
- order cancellation restores stock and voucher usage consistently
- return and warranty requests reserve quantities independently per order item
- role and permission changes remain aligned with controller authorization metadata
- chat sessions enforce ownership while allowing an administrator to take over an escalated conversation
- reporting produces consistent monthly and quarterly projections before Excel generation

## Isolation and Safety

The automated suite does not:

- read secrets from `appsettings.json`
- run EF Core migrations
- connect to the development or production SQL Server database
- send real Gmail messages
- call live Google, GHN, VNPay, or Gemini endpoints
- write uploads into production `wwwroot` folders

Live provider checks belong in a separate sandbox acceptance checklist because they require credentials, network access, and provider availability.

## Technology

- xUnit
- FluentAssertions
- Moq
- Microsoft.NET.Test.Sdk
- Entity Framework Core SQLite

## Running Tests

From the outer `BEShoe` directory:

```powershell
dotnet test .\BEShoe.sln
```

Run one project:

```powershell
dotnet test .\Tests\BEShoe.UnitTests\BEShoe.UnitTests.csproj
dotnet test .\Tests\BEShoe.IntegrationTests\BEShoe.IntegrationTests.csproj
```

Run one feature:

```powershell
dotnet test .\BEShoe.sln --filter "FullyQualifiedName~ProductServiceTests"
dotnet test .\BEShoe.sln --filter "FullyQualifiedName~WarrantyServiceTests"
```

## Verified Baseline

The current baseline is:

- 59 passing unit test cases
- 109 passing integration test cases
- 168 passing backend test cases in total

Theory rows are counted as separate test cases.

## Adding Tests

1. Put deterministic validation or isolated decision tests in `BEShoe.UnitTests`.
2. Put persistence, relationship, transaction, ownership, and rollback tests under `BEShoe.IntegrationTests/Features/<Feature>`.
3. Keep each test independent from execution order and shared mutable state.
4. Assert both the returned result and persisted state for database workflows.
5. Cover success, validation failure, authorization failure, and rollback paths.
6. Mock external providers; do not make the default suite depend on live services.
