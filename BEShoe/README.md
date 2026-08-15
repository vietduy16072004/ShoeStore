# BEShoe Backend

BEShoe is the ASP.NET Core Web API for the Shoe Store platform. It owns authentication, authorization, catalog and inventory data, checkout and payment orchestration, order fulfillment, customer support, after-sales workflows, reporting, email delivery, and persistence in SQL Server.

## Runtime and Dependencies

- .NET 6 / ASP.NET Core Web API
- Entity Framework Core 6 and SQL Server
- JWT bearer authentication
- Google identity-token verification
- SignalR
- MailKit
- GHN HTTP APIs
- VNPAY.NET
- Gemini REST API
- ClosedXML
- Swagger/OpenAPI

The application targets `net6.0`. .NET 6 is out of support, so an upgrade to a supported LTS release is recommended before production deployment.

## Solution Layout

```text
BEShoe/
|-- BEShoe.sln
|-- BEShoe/
|   |-- Attributes/             Custom authorization attributes and filters
|   |-- Controllers/            REST API endpoints
|   |-- Data/
|   |   |-- ApplicationDbContext.cs
|   |   |-- Configurations/     EF Core Fluent API mappings
|   |   `-- Seeders/            Role, permission, or initial-data support
|   |-- DTO/                    Request and response contracts
|   |-- Enums/                  Order, return, warranty, voucher, and product states
|   |-- Extensions/             Dependency injection and application registration
|   |-- Hubs/                   SignalR hubs
|   |-- Interfaces/             Service abstractions
|   |-- Middlewares/            Reserved for custom middleware
|   |-- Migrations/             EF Core migration history
|   |-- Models/                 Persisted domain/data entities
|   |-- Repositories/           Reserved for a future repository layer
|   |-- Services/
|   |   |-- BackgroundServices/ Scheduled cleanup work
|   |   `-- ExternalServices/   GHN, VNPay, Gemini, and SMTP adapters
|   |-- Settings/               Typed configuration models
|   |-- wwwroot/                Public images and uploaded evidence files
|   |-- Program.cs              Application composition and HTTP pipeline
|   `-- appsettings.Example.json
`-- Tests/
    |-- BEShoe.UnitTests/        Isolated validation and business-rule tests
    |-- BEShoe.IntegrationTests/ EF Core and service integration tests
    `-- README.md                Test architecture and execution guide
```

Detailed backend documentation:

- [Automated testing strategy and test inventory](./Tests/README.md)
- [Frontend architecture and integration guide](../FEShoe/README.md)
- [Repository overview and local setup](../README.md)

## Layer Responsibilities

### Controllers

Controllers translate HTTP requests into service calls, apply route and authorization metadata, and return API responses. Business rules should remain in services rather than controllers.

### Interfaces and Services

Every major feature exposes a service contract in `Interfaces/` and an implementation in `Services/`. This keeps controllers dependent on abstractions and makes isolated testing possible.

Service implementations handle validation, permissions beyond route-level checks, Entity Framework queries, state transitions, stock changes, transactions, and integration orchestration.

### DTOs

DTOs define API payloads and prevent controllers from exposing EF Core entity graphs directly. Request DTOs contain validation metadata where applicable; response DTOs flatten related names, prices, images, statuses, and customer-safe fields.

### Models and Configurations

Models represent persisted entities. `ApplicationDbContext` declares DbSets, while Fluent API classes under `Data/Configurations` define keys, foreign keys, indexes, precision, delete behavior, and relationship cardinality.

`ApplyConfigurationsFromAssembly` loads these mappings during context construction.

### External Services

- `GhnService` loads locations, calculates fees, and creates/tracks GHN shipments.
- `VnPayService` creates signed payment URLs and validates VNPay callbacks.
- `GeminiApiService` builds the store-aware prompt and obtains AI responses.
- `SmtpEmailService` sends temporary passwords, vouchers, and order emails.

### Background Services

`VnpayCheckoutSessionCleanupService` removes expired temporary VNPay checkout sessions. This prevents abandoned payment attempts from accumulating indefinitely without exposing manual cleanup to users.

## Data Model

Main aggregate groups include:

- Identity: `User`, `Role`, `Permission`, `RolePermission`
- Catalog: `Brand`, `Category`, `Product`, `ProductDetail`, `ProductImage`, `Size`, `Variant`
- Promotions: `DiscountEvent`, `EventDetail`, `Voucher`, `UserVoucher`, `VoucherUsage`
- Shopping: `CartItem`
- Orders: `Order`, `OrderDetail`, `VnpayCheckoutSession`
- Delivery: `Carrier`, `Shipment`, `HistoryShipping`
- Community: `ProductComment`
- Chat: `ChatSession`, `ChatMessage`
- Returns: `ReturnRequest`, `ReturnRequestItem`, `ReturnRequestImage`
- Warranties: `WarrantyPolicy`, `WarrantyRequest`, `WarrantyRequestItem`, `WarrantyRequestImage`

Notable design decisions:

- A shipment references its order; the order does not need a duplicate `Shipment_Id` foreign key.
- Product comments use `Parent_Id` for the intentional self-reference between a customer comment and a staff reply.
- Return and warranty requests contain item rows so part of an order quantity can be processed independently.
- Voucher usage is recorded separately from voucher assignment.
- Warranty months and return-window days are snapshotted onto orders to preserve the policy agreed at purchase time.
- VNPay checkout sessions temporarily hold pending checkout data and do not represent completed orders.

## API Modules

### Authentication (`AuthController`)

- Local login and registration
- Google login
- Forgot-password temporary credential delivery
- Current profile retrieval and update
- Password change
- Logout
- Disabled-account rejection

New registrations receive the Customer role. Authenticated non-customer roles are directed to the administrative application by the frontend.

### Catalog and inventory

- `CatalogController`: public catalog search, filtering, paging, and active-event data
- `ProductController`: product reads plus multipart create/update/delete
- `ProductDetailController`: size/color inventory combinations and detail images
- `BrandController`, `CategoryController`, `SizeController`, `VariantController`: reference-data management

Public GET operations are anonymous where required. Mutations use `MANAGE_PRODUCT` authorization.

### Discounts and vouchers

- `DiscountEventsController`: public event reads and administrative event management
- `VoucherController`: public/assigned voucher discovery, validation, CRUD, and email distribution

These operations share the `MANAGE_DISCOUNT` permission for administration.

### Cart and checkout

- `CartController`: read, add, merge, update, remove, and synchronize cart lines
- `CheckoutController`: authenticated cart checkout, anonymous/authenticated Buy Now, and VNPay callback handling
- `LocationController`: GHN province, district, ward, and fee proxies

Checkout performs authoritative server-side validation. Frontend prices, voucher discounts, fees, and stock are never trusted as final values.

### Orders and shipment

- `OrderController`: admin order list/detail/status management and customer-owned order history/detail/cancellation
- `ShipmentController`: admin shipment list/tracking and customer-owned shipment tracking

The normal order path is `Pending` for VNPay preparation, `InProgress` after successful payment or COD creation, `Confirmed` after staff approval, `Shipping` after shipment creation, and then `Success` or `Canceled` as applicable.

### Chat and comments

- `ChatController`: session listing, session resolution, history loading, and session lifecycle
- `ChatHub`: SignalR rooms, customer/admin messages, AI responses, and escalation notifications
- `ProductCommentController`: public comments, authenticated comments, staff replies, unread management, and deletion

### Returns and warranties

- `ReturnController`: eligibility, request creation, customer history, cancellation, admin review, refunds/exchanges, and status updates
- `WarrantyController`: policy management, eligibility, request creation, customer history, cancellation, admin review, repair/replacement, and status updates

### Administration and reporting

- `UserController`: list/detail/create/update, deactivate, and reactivate users
- `RoleController`: role CRUD, permission discovery, and role-permission assignment
- `ReportController`: dashboard metrics and Excel export

## Authorization

The backend combines JWT authentication with custom permission checks.

Current permission identifiers include:

| Permission | Purpose |
|---|---|
| `VIEW_REPORT` | Dashboard and report export |
| `MANAGE_CHAT` | Chat and product-comment support |
| `MANAGE_PRODUCT` | Products, inventory, brands, categories, sizes, and variants |
| `MANAGE_DISCOUNT` | Discount events and vouchers |
| `MANAGE_ORDER` | Orders, shipments, returns, and warranties |
| `MANAGE_USER` | User administration |
| `MANAGE_ROLE` | Roles and permission assignment |

`RequirePermissionAttribute` protects controller classes or actions. Explicit public endpoints use `AllowAnonymous`. The built-in Admin role acts as the full-access administrator, while other staff roles receive only assigned permissions.

## Checkout Integrity

### COD

1. Validate lines, ownership/guest payload, inventory, voucher, and delivery details.
2. Calculate authoritative subtotal, voucher discount, and shipping fee.
3. Create the order and order details inside a database transaction.
4. Decrease stock and record voucher usage.
5. Clear only checked-out cart lines for authenticated cart checkout.
6. Commit and send the confirmation email.

### VNPay

1. Validate checkout but do not create an order or decrease stock.
2. Store a temporary `VnpayCheckoutSession` and redirect to VNPay.
3. Validate callback signature and response code.
4. On cancellation/failure, preserve cart or Buy Now state and return to checkout.
5. On verified success, run the authoritative checkout transaction, create the order, decrease stock, and mark payment details.
6. Move the completed order from `Pending` to `InProgress`.

This separation prevents canceled VNPay attempts from producing orders or consuming inventory.

## Chat Processing

1. The caller resolves a session associated with its user ID or anonymous browser session ID.
2. `ChatController` returns persisted history.
3. `ChatHub.JoinSession` adds the connection to a SignalR group.
4. Customer messages are saved as `ChatMessage` rows.
5. While `IsBotActive` is true, `GeminiApiService` receives store/catalog/promotion context and returns a response.
6. AI messages are persisted and broadcast to the session.
7. Escalation phrases disable bot participation and notify the admin group.
8. Staff join the same session, review history, and send messages as Admin.
9. Session lifecycle fields (`IsActive`, `ClosedAt`) support reset and closure.

The backend verifies session ownership for customer history APIs so one authenticated user cannot read another user's conversation by guessing a session ID.

## Configuration

Copy the safe template before running locally:

```powershell
Copy-Item .\BEShoe\appsettings.Example.json .\BEShoe\appsettings.json
```

When running from this directory, the project directory is the inner `BEShoe/` folder. Required configuration sections are:

| Section | Keys |
|---|---|
| SQL Server | `ConnectionStrings:DefaultConnection` |
| Google | `Authentication:Google:ClientId`, `ClientSecret` |
| JWT | `JwtConfig:Secret` |
| VNPay | `TmnCode`, `HashSecret`, `BaseUrl`, `CallbackUrl`, `Version`, `OrderType` |
| GHN | `Token`, `ShopId`, `BaseUrl` |
| Gemini | `ApiKey`, `BaseUrl` |
| Email | SMTP host/port, sender, username, app password, SSL mode, frontend URL |

For local development, prefer .NET User Secrets for credential values:

```powershell
Set-Location .\BEShoe
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_CONNECTION_STRING"
dotnet user-secrets set "JwtConfig:Secret" "YOUR_LONG_RANDOM_SECRET"
dotnet user-secrets set "Email:Password" "YOUR_GOOGLE_APP_PASSWORD"
```

Do not add real values to `appsettings.Example.json`.

## Database Setup

### Visual Studio Package Manager Console

Select `BEShoe` as the default project and run:

```powershell
Update-Database
```

Create migrations only after reviewing model/configuration changes:

```powershell
Add-Migration DescriptiveMigrationName
Update-Database
```

### .NET CLI

From the outer `BEShoe/` directory:

```powershell
dotnet ef database update --project .\BEShoe\BEShoe.csproj --startup-project .\BEShoe\BEShoe.csproj
```

## Running the API

```powershell
dotnet restore .\BEShoe.sln
dotnet run --project .\BEShoe\BEShoe.csproj
```

Development endpoints are configured in `Properties/launchSettings.json`:

- `https://localhost:7108`
- `http://localhost:5172`
- Swagger: `https://localhost:7108/swagger`
- SignalR: `https://localhost:7108/chatHub`

Only one API process can own port `7108`. If Visual Studio reports `Failed to bind to address` or `address already in use`, stop the existing BEShoe process before starting another instance.

## Tests

The solution contains two xUnit test projects with different scopes:

| Project | Scope | Infrastructure |
|---|---|---|
| `BEShoe.UnitTests` | DTO validation, authorization, pricing, vouchers, account activation, temporary passwords, cart availability, and product-detail constraints | Isolated test doubles plus SQLite in-memory only when EF-backed behavior is required |
| `BEShoe.IntegrationTests` | Cart persistence, checkout transactions, VNPay success/cancellation, guest Buy Now, and shipment ownership | A fresh SQLite in-memory relational database for each test |

The current verified baseline contains 29 unit test cases and 12 integration test cases. Parameterized xUnit theories may cause the executed case count to be higher than the number of test methods.

The suite never uses the development SQL Server database and never calls live Google, GHN, VNPay, Gemini, or SMTP services. External effects are replaced with deterministic fakes or mocks.

Run the complete backend test suite:

```powershell
dotnet test .\BEShoe.sln
```

Run a specific project:

```powershell
dotnet test .\Tests\BEShoe.UnitTests\BEShoe.UnitTests.csproj
dotnet test .\Tests\BEShoe.IntegrationTests\BEShoe.IntegrationTests.csproj
```

Behavioral coverage includes:

- phone-number and Gmail-address validation
- Admin bypass, assigned permission access, and forbidden permission access
- active-event pricing and exclusion of invalid discount periods
- voucher assignment, percentage limits, and maximum discount caps
- cart creation, quantity merging, stock limits, and unavailable-line handling
- empty/out-of-stock checkout rejection and transaction rollback
- authenticated COD checkout and anonymous Buy Now
- VNPay cancellation without orders or inventory changes
- successful VNPay order creation and inventory updates
- temporary-password email delivery and password rollback when email fails
- user deactivation, login rejection, and reactivation
- product-detail negative quantity and cart-reference delete constraints
- customer shipment ownership and cross-account access rejection

See [Tests/README.md](./Tests/README.md) for the complete file-by-file inventory, isolation model, commands, and conventions for adding tests.

## Static Files

`wwwroot` contains catalog banners, product images, product-detail images grouped by product, and return/warranty evidence. The API configures static-file MIME support including AVIF.

For production, validate upload size/type, generate collision-resistant filenames, scan untrusted uploads, and use object storage rather than relying on a single server's local disk.

## Security Checklist

- `appsettings.json` is excluded by the repository root `.gitignore`.
- Never commit connection strings, OAuth secrets, JWT keys, VNPay hashes, GHN tokens, Gemini keys, or SMTP app passwords.
- If a key appears in Git history, remove it from history and rotate it immediately.
- Keep customer ownership checks on order, shipment, chat, return, and warranty detail APIs.
- Keep authorization server-side; frontend permission filtering is only a usability feature.
- Use HTTPS and deployment-specific CORS origins outside local development.
- Avoid returning exception stack traces to the frontend in production.

## Architectural Notes

The service interfaces, DTOs, controllers, configurations, and tests give the project useful separation of concerns. It is not yet a multi-project Clean Architecture solution because domain, application, infrastructure, and API code compile in one project and EF Core entities still represent persistence directly.

A future migration could split the solution into Domain, Application, Infrastructure, and API projects while preserving existing endpoint contracts. That refactor is optional and should be driven by maintenance/deployment needs rather than performed only for naming compliance.
