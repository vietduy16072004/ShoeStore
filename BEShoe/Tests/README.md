# BEShoe Automated Test Suite

## Purpose

The `Tests` directory verifies the backend's highest-risk business rules without depending on a developer's SQL Server instance or live third-party services. The suite focuses on authorization, pricing, inventory, checkout transactions, payment callbacks, account state, and resource ownership.

The test projects are part of `BEShoe.sln` and can be executed together or independently.

## Project Structure

```text
Tests/
|-- BEShoe.UnitTests/
|   |-- Authorization/       Permission-filter behavior
|   |-- DTO/                 Data-annotation validation
|   |-- Services/            Isolated service and business-rule tests
|   `-- TestHelpers/         Reusable SQLite unit-test database support
|-- BEShoe.IntegrationTests/
|   |-- Services/            Relational service workflow tests
|   `-- TestInfrastructure/  Database lifecycle and deterministic test data
`-- README.md
```

## Test Projects

### `BEShoe.UnitTests`

Unit tests target one validation rule, authorization decision, or service behavior at a time. Moq and small fake implementations replace external side effects. EF-dependent services use an isolated SQLite in-memory database rather than the development database.

Current files and responsibilities:

| Test file | Verified behavior |
|---|---|
| `Authorization/RequirePermissionAttributeTests.cs` | Admin accounts can access every permission; employees with the required permission are allowed; employees without it receive a forbidden result. |
| `DTO/CheckoutRequestDtoValidationTests.cs` | Recipient phone numbers must contain exactly ten digits; checkout email addresses must use the accepted Gmail format; valid contact information passes validation. |
| `Services/PriceServiceTests.cs` | Original pricing is preserved without an applicable event; the best active discount is applied once; inactive, future, and expired events are ignored. |
| `Services/VoucherServiceTests.cs` | Percentage vouchers respect maximum discounts; a zero cap is treated as unlimited; assigned vouchers reject unrelated users; percentages above 100 are rejected. |
| `Services/UserActivationServiceTests.cs` | Deactivation preserves the user record while blocking login; reactivation restores login access. |
| `Services/AuthEmailServiceTests.cs` | Forgot Password generates an immediately usable temporary password; a failed email delivery restores the previous password state. |
| `Services/CartCheckoutServiceTests.cs` | Cart lines expose current availability; checkout includes only available items; an all-unavailable cart cannot create an order; negative product-detail stock is rejected; deleting a detail referenced by a cart returns a business-safe message. |

### `BEShoe.IntegrationTests`

Integration tests execute real services against Entity Framework Core and a relational SQLite in-memory database. They verify relationships, persistence, transactions, rollbacks, and ownership checks across multiple entities.

Current files and responsibilities:

| Test file | Verified behavior |
|---|---|
| `Services/CartServiceTests.cs` | Adding a new configuration creates one cart row; adding the same configuration merges quantity; requests above stock are rejected without corrupting existing data. |
| `Services/CheckoutServiceTests.cs` | Empty and insufficient-stock checkouts are rejected safely; COD creates an order and clears purchased cart lines; guest Buy Now creates an order without a user; VNPay cancellation creates no order and changes no stock; verified VNPay success creates an `InProgress` order and commits inventory changes. |
| `Services/ShipmentServiceTests.cs` | A customer can read tracking for their own shipment and cannot read another customer's shipment. |

## Isolation and Safety

Each database-backed test creates a new SQLite in-memory connection, keeps it open for the test lifetime, calls `EnsureCreated`, and disposes both the context and connection afterward. Tests therefore remain independent and repeatable.

The suite does not:

- read credentials from `appsettings.json`
- run EF Core migrations
- connect to the development or production SQL Server database
- call Google, GHN, VNPay, Gemini, or Gmail SMTP
- write uploaded files into the application's `wwwroot` directories

Email and integration boundaries are represented by mocks or deterministic fakes. This keeps test results independent of network availability and third-party sandbox state.

## Technology

- xUnit for test execution and parameterized theories
- FluentAssertions for readable assertions
- Moq for service-boundary test doubles
- Microsoft.NET.Test.Sdk for test discovery
- Entity Framework Core SQLite 6.0.36 for relational in-memory tests

## Running the Tests

Run all backend tests from the outer `BEShoe` directory:

```powershell
dotnet test .\BEShoe.sln
```

Run only unit tests:

```powershell
dotnet test .\Tests\BEShoe.UnitTests\BEShoe.UnitTests.csproj
```

Run only integration tests:

```powershell
dotnet test .\Tests\BEShoe.IntegrationTests\BEShoe.IntegrationTests.csproj
```

Use normal console verbosity when diagnosing a failure:

```powershell
dotnet test .\BEShoe.sln --logger "console;verbosity=normal"
```

Run a single test class with a fully qualified name filter:

```powershell
dotnet test .\BEShoe.sln --filter "FullyQualifiedName~CheckoutServiceTests"
```

## Current Baseline

The last repository verification completed successfully with:

- 29 unit test cases
- 12 integration test cases
- 41 total passing test cases

Theory data rows are reported as separate test cases, so this count is intentionally greater than the number of public test methods.

## Adding Tests

When adding or changing a business rule:

1. Place deterministic validation and decision tests in `BEShoe.UnitTests`.
2. Place transaction, relationship, persistence, and rollback scenarios in `BEShoe.IntegrationTests`.
3. Create independent test data; do not depend on execution order or shared mutable state.
4. Assert both the returned result and persisted state for database workflows.
5. Cover the failure path as well as the successful path, especially for inventory, payment, email, and authorization logic.
6. Keep external APIs behind mocks or fakes; live sandbox checks belong in a separate manual verification process.
