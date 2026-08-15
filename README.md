# Shoe Store Management and E-commerce Platform

Shoe Store is a full-stack footwear e-commerce and store management system. It provides a public shopping experience for customers and guests, an operational workspace for staff, and role-based administration for the store owner.

The repository contains an ASP.NET Core Web API backend (`BEShoe`), a React single-page application (`FEShoe`), automated backend tests, and a screenshot gallery (`Images`).

## Highlights

- Public product catalog with search, brand/category filters, product variants, stock visibility, discount events, and vouchers.
- Customer and guest buy-now checkout flows with GHN location/shipping-fee integration.
- Shopping cart, COD checkout, VNPay sandbox checkout, order history, cancellation, and shipment tracking.
- Product comments with staff replies and unread-comment management.
- Return and warranty workflows handled per order item and quantity.
- Configurable warranty policy that is snapshotted onto each order.
- AI-assisted customer chat using Gemini, SignalR real-time messaging, persistent sessions, and staff escalation.
- Role and permission management with permission-aware API authorization and admin navigation.
- Product, inventory, discount, voucher, user, order, shipment, return, and warranty administration.
- Dashboard reports and Excel export.
- Transactional email for order confirmation, temporary passwords, voucher distribution, and policy links.

## Repository Layout

```text
source code/
|-- BEShoe/                  ASP.NET Core Web API solution and tests
|   |-- BEShoe/              Main API project
|   `-- Tests/               Unit and integration tests
|-- FEShoe/                  React and Vite frontend
|-- Images/                  Project screenshots used by this documentation
|-- .gitignore               Repository-wide generated-file and secret rules
`-- README.md                Project overview and setup entry point
```

Detailed documentation:

- [Backend architecture and API guide](./BEShoe/README.md)
- [Frontend architecture and UI guide](./FEShoe/README.md)
- [Screenshot gallery](./Images/README.md)

## Technology Stack

### Backend

- .NET 6 and ASP.NET Core Web API
- Entity Framework Core 6 with SQL Server
- JWT bearer authentication and Google sign-in
- Custom role/permission authorization
- SignalR for real-time chat
- MailKit for SMTP email
- GHN APIs for Vietnamese address data, shipping fees, and shipments
- VNPay sandbox integration
- Gemini API for AI-assisted product consultation
- ClosedXML for Excel reports
- Swagger/OpenAPI

### Frontend

- React 19
- React Router 7
- Vite 8
- Tailwind CSS 3 plus feature-specific CSS
- Lucide React icons
- Microsoft SignalR client
- Native Fetch-based API modules

## Architecture Overview

```mermaid
flowchart LR
    U[Customer or Staff Browser] --> FE[React SPA]
    FE -->|REST and JWT| C[ASP.NET Core Controllers]
    FE <-->|SignalR| H[ChatHub]
    C --> S[Application Services]
    H --> S
    S --> EF[Entity Framework Core]
    EF --> DB[(SQL Server)]
    S --> GHN[GHN API]
    S --> VNPAY[VNPay]
    S --> GEMINI[Gemini API]
    S --> SMTP[SMTP / Gmail]
```

The backend currently follows a layered monolith structure: controllers expose HTTP contracts, interfaces define service boundaries, services implement business rules, DTOs isolate API payloads, models represent persisted entities, and EF Core configurations define database mappings. It is intentionally documented as the architecture that exists today rather than as a multi-project Clean Architecture implementation.

## Main Workflows

### Catalog and purchasing

1. Guests and customers browse products, active discount events, and public vouchers.
2. A shopper selects size, color/variant, and quantity from a product card or detail page.
3. Authenticated customers can add the item to their cart; both guests and authenticated customers can use Buy Now.
4. Checkout loads GHN provinces, districts, wards, and a shipping-fee quotation.
5. COD creates an order directly. VNPay creates a temporary checkout session and creates the order only after a verified successful callback.
6. Successful orders snapshot prices, voucher discounts, return-window days, and warranty months.
7. The system sends an HTML confirmation email and exposes order history to authenticated customers.

### Fulfillment

1. Staff review orders in `InProgress` and confirm valid orders.
2. A confirmed order can be submitted to GHN.
3. Creating the shipment advances the order to shipping and stores the tracking code and shipment history.
4. Customers can view their own shipment details; internal shipment data remains permission-protected.

### Returns and warranties

- Eligibility is calculated per order detail and quantity, not only per whole order.
- A product unit already returned or reserved by another active after-sales request is not available again.
- Return requests can be resolved by refund or product exchange.
- Warranty requests support repair or replacement.
- Evidence images, requested quantities, approved quantities, notes, and status histories are persisted.
- Warranty duration is configured globally for new orders and copied to each order so later policy changes do not alter earlier purchases.

### Customer support chat

1. The frontend resolves an anonymous or authenticated chat session.
2. Historical messages are loaded through the Chat API.
3. SignalR joins the browser to the session group.
4. Customer messages are persisted and sent to Gemini while the bot is active.
5. Product and discount tokens returned by AI are rendered as UI cards for customers.
6. Requests for a staff member disable the bot and notify the admin group.
7. Staff can review the history, join the same SignalR room, and reply in real time.

## Screenshots

### Customer storefront

![Homepage discount event and filters](./Images/HomePage_1.png)

The homepage places the active campaign banner above the catalog and provides product search and filtering.

![Homepage product cards](./Images/HomePage_2.png)

Product cards expose pricing, active discounts, quick purchase, cart actions, and product-detail navigation.

### Checkout and customer account

![Shopping cart](./Images/CartPage.png)

The cart separates purchasable and unavailable inventory and calculates the checkout subtotal from eligible lines.

![Checkout](./Images/CheckoutPage.png)

Checkout collects delivery details, resolves GHN locations and fees, applies vouchers, and supports COD or VNPay.

### Administration and support

![Administration dashboard](./Images/AdminPage.png)

The dashboard summarizes operational data and exposes only the navigation authorized by the signed-in user's permissions.

![Customer AI chat](./Images/ChatBotAI.png)

The customer chat widget combines persistent history, AI assistance, rich product/event cards, and real-time escalation.

![Staff real-time chat](./Images/ChatRealtime.png)

Staff can inspect customer sessions and continue an escalated conversation in real time.

See [Images/README.md](./Images/README.md) for the complete gallery.

## Local Development

### Prerequisites

- Windows, macOS, or Linux with the .NET 6 SDK
- SQL Server 2019 or newer (SQL Server Express is sufficient)
- Node.js 20.19+ or 22.12+
- npm
- Visual Studio 2022, VS Code, or another compatible editor
- Optional sandbox/development credentials for Google OAuth, GHN, VNPay, Gemini, and Gmail SMTP

### 1. Configure the backend

The real `appsettings.json` is intentionally excluded from Git. Create it from the safe template:

```powershell
Copy-Item .\BEShoe\BEShoe\appsettings.Example.json .\BEShoe\BEShoe\appsettings.json
```

Update the local file with your SQL Server connection and integration credentials. Never commit the resulting file.

### 2. Create or update the database

From Visual Studio Package Manager Console with `BEShoe` selected as the default project:

```powershell
Update-Database
```

Or from a terminal:

```powershell
dotnet ef database update --project .\BEShoe\BEShoe\BEShoe.csproj --startup-project .\BEShoe\BEShoe\BEShoe.csproj
```

### 3. Run the backend

```powershell
dotnet run --project .\BEShoe\BEShoe\BEShoe.csproj
```

The development profile normally exposes:

- API and Swagger: `https://localhost:7108`
- HTTP fallback: `http://localhost:5172`
- SignalR hub: `https://localhost:7108/chatHub`

### 4. Run the frontend

```powershell
Set-Location .\FEShoe
npm install
npm run dev
```

Open `http://localhost:5173`.

### 5. Run backend tests

```powershell
dotnet test .\BEShoe\BEShoe.sln
```

## Security and Repository Hygiene

This repository must not contain production secrets. The root `.gitignore` excludes:

- `appsettings.json` and environment-specific appsettings files
- `.env` files except explicit examples
- SQL Server database/backup files
- private keys, certificates, and local secret stores
- .NET and Node build output
- IDE and operating-system metadata

Before the first push, verify the repository after Git is initialized:

```powershell
git status --short
git check-ignore -v .\BEShoe\BEShoe\appsettings.json
git grep -n -I -E "(HashSecret|ClientSecret|ApiKey|Password|JwtConfig)"
```

If a secret was ever committed, adding it to `.gitignore` is not sufficient. Remove it from Git history and rotate the credential before publishing the repository.

Recommended production practices:

- Store secrets in environment variables, .NET User Secrets, or a managed secret vault.
- Replace localhost callback and frontend URLs for each deployment environment.
- Move user uploads from local `wwwroot` storage to durable object storage when deploying multiple instances.
- Upgrade from .NET 6, which is out of support, before a production deployment.
- Configure allowed CORS origins explicitly per environment.

## Senior Review Notes

The codebase has broad real-world coverage: transactional checkout, inventory protection, third-party integrations, permission-aware operations, persistent real-time chat, item-level after-sales workflows, and automated backend tests. These are stronger than a basic CRUD portfolio project.

The main architectural constraints are that all backend layers still live in one project, frontend API configuration is development-oriented, external integrations require environment-specific hardening, and local file storage is not horizontally scalable. These are reasonable next refactoring targets but do not prevent local development or demonstration.

## License

No open-source license is currently declared. Treat the source code as private unless the repository owner adds a license.
