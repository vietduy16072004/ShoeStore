# FEShoe Automated Test Suite

## Purpose

Frontend tests verify reusable business behavior, route protection, API error handling, data mapping, browser storage, and critical customer interactions. The suite uses Vitest with React Testing Library in a jsdom environment.

## Feature Layout

```text
src/tests/
|-- Features/
|   |-- API/Request/                    HTTP headers, parsing, and errors
|   |-- AfterSales/Mapping/             Return and warranty presentation mapping
|   |-- Auth/Session/                   Authentication/session storage
|   |-- Authorization/Permissions/      Permission helpers and default routes
|   |-- Authorization/Routing/          Protected admin routing
|   |-- Catalog/Mapping/                API-to-view product/event mapping
|   |-- Catalog/ProductCard/            Product navigation and commands
|   |-- Checkout/BuyNow/                Buy Now persistence and validation
|   |-- Checkout/VNPay/                 VNPay redirect-state persistence
|   `-- Common/Currency/                Currency input formatting
|-- setup.js                            Shared jest-dom and browser mocks
`-- README.md
```

The first directory is the feature and the second is the subfunction. New tests should follow the same convention, for example:

```text
Features/Product/Create/CreateProductModal.test.jsx
Features/Product/Edit/EditProductPage.test.jsx
Features/Product/Search/ProductSearchModal.test.jsx
```

## Covered Behavior

| Feature | Main scenarios |
|---|---|
| API request | Bearer token attachment, JSON/text parsing, and readable server errors. |
| Auth session | Response normalization, authenticated user storage, logout cleanup, and user-specific chat session keys. |
| Admin authorization | Permission checks, default permitted route selection, unauthenticated redirects, customer rejection, and employee access. |
| Catalog mapping | PascalCase/camelCase compatibility, image URLs, and discount-event mapping. |
| Product card | Card/image navigation and prevention of accidental navigation from Buy Now/Add to Cart actions. |
| Buy Now | Valid selection persistence, invalid payload rejection, and corrupt storage recovery. |
| VNPay | Checkout redirect-state storage, retrieval, and cleanup. |
| After-sales | Return/warranty status labels, resolution labels, and replacement-product mapping. |
| Currency input | Display formatting and numeric value propagation. |

## Commands

From `FEShoe`:

```powershell
npm test
npm run test:watch
npm run test:coverage
npm run build
```

Run one feature:

```powershell
npx vitest run src/tests/Features/Catalog
npx vitest run src/tests/Features/Checkout
```

## Verified Baseline

- 10 passing test files
- 31 passing frontend test cases
- 87.8% statement coverage and 91.21% line coverage for modules imported by the current suite

The coverage percentages describe imported/tested modules, not every JSX page in the application. Browser-level workflows and live provider redirects should be covered separately with an end-to-end environment.

## Adding Tests

1. Place a test under `Features/<Feature>/<Subfunction>`.
2. Prefer user-visible behavior over component implementation details.
3. Mock the API boundary, not internal React state.
4. Test loading, success, empty, validation-error, and server-error states for pages that own data fetching.
5. Keep live VNPay, GHN, Google, Gmail, and Gemini calls outside the deterministic default suite.
