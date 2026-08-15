# FEShoe Frontend

FEShoe is the React single-page application for the Shoe Store platform. It provides the public catalog and shopping experience, authenticated customer account workflows, and a permission-aware administration workspace.

## Technology Stack

- React 19
- React DOM 19
- React Router 7
- Vite 8
- Tailwind CSS 3 and feature-specific CSS files
- Lucide React icons
- Microsoft SignalR JavaScript client
- Native Fetch-based REST client modules

## Requirements

- Node.js 20.19+ or 22.12+
- npm
- BEShoe API available at `https://localhost:7108` for the default development configuration

## Project Structure

```text
FEShoe/
|-- public/                     Public Vite assets
|-- src/
|   |-- api/                    Feature-specific REST clients
|   |-- assets/                 Frontend-owned static assets and styles
|   |-- components/
|   |   |-- admin/              Reusable administration data/modal components
|   |   |-- auth/               Authentication/profile components
|   |   |-- catalog/            Header, footer, product cards, filters, search, cart/buy-now modals
|   |   |-- chat/               Chat widget and rich message cards
|   |   |-- form/               Shared form primitives and validation presentation
|   |   |-- order/              Order, shipment, return, and warranty detail UI
|   |   `-- toast/              Global toast notifications
|   |-- hooks/                  Reusable React state/effect behavior
|   |-- routes/                 Route tree and protected/admin route handling
|   |-- utils/                  Formatting, validation, image, API-error, and permission helpers
|   |-- views/                  Route-level pages grouped by business feature
|   |-- App.jsx                 Application shell
|   `-- main.jsx                React entry point
|-- index.html
|-- package.json
|-- tailwind.config.js
`-- vite.config.js
```

## Feature Folders

### API clients (`src/api`)

API modules are separated by backend resource rather than collected in a single master-data client. Modules cover authentication, brands, categories, products, product details, sizes, variants, catalog, cart, checkout, locations, orders, shipments, discount events, vouchers, comments, chat, users, roles, reports, returns, and warranties.

The shared request helper is responsible for:

- building API URLs
- attaching JWT credentials
- selecting JSON or multipart request handling
- parsing successful responses
- normalizing backend validation/error payloads
- handling authentication failures consistently

### Components (`src/components`)

Components are reusable UI pieces that are not complete routes.

- `catalog`: customer header/footer, event presentation, product cards/grid, filters, global product search, Add to Cart, and Buy Now.
- `chat`: floating customer chat, rich product cards, rich discount-event cards, message token parsing, and SignalR presentation.
- `admin`: shared administrative table/form/modal patterns and shipment/chat/detail components.
- `order`: order and shipment detail modals plus return/warranty request interfaces.
- `auth`: authenticated account actions and password/profile support.
- `toast`: centralized success/error/warning notifications.
- `form`: shared field and validation UI.

### Hooks (`src/hooks`)

Hooks encapsulate reusable stateful behavior such as authentication/session synchronization or other cross-page effects. A hook may call APIs, subscribe/unsubscribe from browser or SignalR events, and return state/actions to components. Hooks must follow React's hook rules and should not render UI.

### Utilities (`src/utils`)

Utilities are stateless helpers used across features. They handle concerns such as:

- currency and date formatting
- formatted numeric input (`1000000` -> `1.000.000`)
- DTO/property normalization
- image URL resolution and fallbacks
- backend validation-message extraction
- authentication and permission checks
- checkout/session-storage helpers

Utilities should not own React component state or trigger navigation directly.

### Views (`src/views`)

Views are route-level screens grouped by domain:

- `auth`: login, register, profile, and password update
- `catalog`: homepage, event page, product listing/detail, and policy pages
- `cart`: cart and cart-line editing
- `checkout`: checkout and checkout result
- `Dashboard`: administrative reporting
- `Product`, `ProductDetail`, `Brand`, `Category`, `Size`, `Variant`: catalog administration
- `DiscountEvent`, `Voucher`: promotion administration
- `Order`, `Shipment`: fulfillment administration and customer order history
- `Return`, `Warranty`: customer and staff after-sales workflows
- `Chat`, `ProductComment`: customer-support administration
- `User`, `Role`: identity and permission administration

Feature-specific create/edit modals live beside their feature page when they are not broadly reusable.

## Routes

### Public and customer routes

| Route | Purpose |
|---|---|
| `/` | Homepage campaign and complete searchable catalog |
| `/events` | Public vouchers and discount events |
| `/products` | Standalone product listing (retained for direct navigation) |
| `/products/:productId` | Customer product detail |
| `/chinhsachbaohanh` | Warranty policy |
| `/chinhsachtrahang` | Return policy |
| `/login` | Local and Google login |
| `/register` | Customer registration |
| `/profile` | Authenticated profile update/password change |
| `/cart` | Authenticated shopping cart |
| `/cart/:cartId/edit` | Edit a cart line |
| `/checkout` | Cart or Buy Now checkout, including guest checkout |
| `/checkout-success` | COD/VNPay result presentation |
| `/orders` | Authenticated customer order history |
| `/after-sales` | Customer return and warranty history |

The chat widget is rendered only on catalog and discount-event experiences, not on login, registration, or administration routes.

### Administration routes

Administration is nested under `/admin` and includes:

- `/admin/dashboard`
- `/admin/products` and product-detail/edit routes
- `/admin/comments` and product comment details
- `/admin/brands`, `/admin/categories`, `/admin/sizes`, `/admin/variants`
- `/admin/discount-events` and event detail
- `/admin/vouchers`
- `/admin/orders`, `/admin/shipments`
- `/admin/returns`, `/admin/warranties`
- `/admin/chats`
- `/admin/users`, `/admin/roles`
- `/admin/no-access`

Customer accounts remain on the storefront after login. Any active non-customer account enters the admin area. The first destination is selected from the account's permissions, with Dashboard preferred when `VIEW_REPORT` is available.

## Permission-aware Administration

The admin sidebar maps each navigation entry to a backend permission:

| Permission | Frontend modules |
|---|---|
| `VIEW_REPORT` | Dashboard |
| `MANAGE_CHAT` | Live chat and product comments |
| `MANAGE_PRODUCT` | Products, details, brands, categories, sizes, variants |
| `MANAGE_DISCOUNT` | Discount events and vouchers |
| `MANAGE_ORDER` | Orders, shipments, returns, warranties |
| `MANAGE_USER` | Users |
| `MANAGE_ROLE` | Roles and permission assignment |

Navigation filtering improves usability but is not a security boundary. BEShoe rechecks JWT identity and permissions for protected APIs.

## Authentication and Browser Storage

The frontend stores the signed-in identity, JWT, role, and permission list in browser storage through the existing authentication helpers. Logout clears authenticated state and user-specific chat-session keys.

Chat session keys are scoped by identity:

- anonymous browsers use an anonymous session key
- authenticated customers use a user-specific session key
- admin users do not create customer-to-bot chat sessions

Session storage is used for short-lived Buy Now and VNPay checkout drafts so cancellation can return the shopper to checkout without creating an order or losing the selected item.

Do not store third-party API secrets in frontend code or Vite environment variables. Anything bundled by Vite can be read by the browser.

## Catalog and Product UI

The homepage contains:

1. A reduced-height discount-event banner linking to `/events`.
2. Brand, category, name, and price filters.
3. Product cards with authoritative product/image data from the catalog API.
4. Buy Now and authenticated Add to Cart actions.
5. Footer contact and policy navigation.

The header search opens an overlay with clear/close actions and horizontal product results. Selecting a result navigates to customer product detail.

Product detail reloads all product-specific state whenever `productId` changes. This prevents a previous product's active image, selected size/color, or stock state from leaking into the next route.

## Cart and Checkout

### Cart

- Cart lines display requested quantity and current inventory.
- Unavailable lines are separated from purchasable lines.
- Checkout totals and actions use purchasable lines only.
- If no purchasable lines remain, the UI presents an empty-cart state and hides the order summary/payment action.

### Buy Now

Buy Now is available to guests and authenticated customers. The shopper selects size, variant, and quantity, then the selected line is stored temporarily and passed to checkout without adding it to the cart.

### Checkout

- Authenticated shoppers receive profile defaults; guests enter all recipient fields.
- Phone input accepts exactly ten digits.
- Email validation requires the configured Gmail-style address rule used by the project.
- Province/district/ward controls call Location API endpoints backed by GHN.
- Shipping fee recalculates from the selected address and order contents.
- Voucher validation and discount calculation come from the backend.
- COD and VNPay share order-detail validation.

VNPay cancellation returns to checkout with a message and preserved checkout state. The success page appears only after a verified successful payment/order response.

## Returns and Warranties

Customer order details explain the return window and warranty expiration captured on the order. Eligible quantities are calculated per product line:

- units already returned are not warranty-eligible
- units reserved in another active request cannot be requested twice
- unaffected quantities remain eligible

Return requests support refund or product exchange. Warranty requests support repair or replacement. Staff detail views expose only the controls relevant to the selected next status; for example, selecting an exchange state shows replacement-product selection without requiring a duplicate resolution choice.

## Real-time Chat

The customer widget:

1. resolves the correct anonymous or user session
2. loads history through the Chat API
3. connects to `/chatHub`
4. invokes `JoinSession`
5. sends messages and receives Customer, AI, System, or Admin messages in real time
6. renders `[PRODUCT_CARD:id]` and discount-event tokens as rich cards
7. supports reset/close behavior

The staff chat page joins the admin notification group, lists active sessions, loads the selected session's messages, and joins that session for direct replies. Rich product/event tokens are view-only in admin chat and do not navigate staff into customer catalog routes.

## Styling Conventions

- Operational admin screens use compact tables, stable columns, and permission-filtered navigation.
- Customer pages use larger product imagery while maintaining a consistent header/footer.
- Lucide icons are used for familiar actions.
- Toasts communicate success, validation failures, and API errors; raw stack traces should not be displayed.
- Cards use restrained radii and are not nested as page-section decoration.
- Desktop pages are designed to remain usable at browser zoom 100%, with responsive behavior for narrower viewports.
- Numeric money fields use formatted display values while requests send normalized numbers.

## Development

Install dependencies:

```powershell
npm install
```

Start Vite:

```powershell
npm run dev
```

Build production assets:

```powershell
npm run build
```

Preview the production build:

```powershell
npm run preview
```

Run ESLint:

```powershell
npm run lint
```

The development URL is normally `http://localhost:5173`.

## Backend Connectivity

The current API helper targets the local BEShoe HTTPS endpoint:

```text
https://localhost:7108/api
```

SignalR uses the corresponding `/chatHub` endpoint. Ensure the ASP.NET Core development certificate is trusted and BEShoe CORS includes the Vite origin.

For deployment, the next recommended frontend configuration change is to read the public API base URL from a non-secret Vite variable such as `VITE_API_BASE_URL`. This value is safe only for public URLs; credentials must remain on the backend.

## Troubleshooting

### API requests fail with a certificate error

Trust the .NET development certificate:

```powershell
dotnet dev-certs https --trust
```

### Requests return 401 or 403

- Confirm the JWT has not expired.
- Confirm the account is active.
- Confirm the role contains the required permission.
- Log out and sign in again after role/permission changes so the frontend receives current claims/permissions.

### Chat does not connect

- Verify BEShoe is running on port `7108`.
- Verify `/chatHub` is mapped.
- Check CORS and browser certificate errors.
- Confirm an admin page is not trying to initialize the customer bot widget.

### A new product route shows an old image

Ensure route-dependent product state is reset and refetched when `productId` changes. The main image must be selected from the newly loaded product only.

## Security Notes

- The frontend must never contain SQL credentials, SMTP passwords, OAuth client secrets, JWT signing secrets, GHN tokens, VNPay hash secrets, or Gemini keys.
- Local/session storage is convenient but vulnerable to injected JavaScript; maintain strict output handling and avoid rendering untrusted HTML.
- Permission-aware menus are not authorization. All protected actions must be enforced by BEShoe.
- Do not expose backend exception stack traces in customer toasts.
- Validate uploads and all checkout values again on the backend.

## Screenshots

Project screenshots are documented in [../Images/README.md](../Images/README.md).
