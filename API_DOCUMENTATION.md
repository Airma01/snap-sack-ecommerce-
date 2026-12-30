# SnapSack REST API v1

Base URL: `https://<host>/api/v1`. Swagger UI is available at `/swagger`.

## Configuration

Configure the database through `ConnectionStrings:DefaultConnection` and set a stable JWT signing key of at least 32 bytes. Use ASP.NET Core User Secrets for local development and environment variables or a secret store in deployment. Do not commit real values.

Example environment configuration (placeholders only):

```sh
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=SnapSack;Username=<user>;Password=<secret>"
Jwt__SigningKey="<at-least-32-random-bytes>"
Jwt__Issuer="SnapSack"
Jwt__Audience="SnapSack.Mobile"
```

`Jwt:SigningKey` is required at startup and must remain stable across instances and restarts. Set it through User Secrets for local work or a secret manager/environment variable in deployment. The application will not start without it. Swagger is enabled only in Development.

The repository previously contained a PostgreSQL password in `appsettings.json`. That value has been removed; rotate it anywhere it may have been used, since removing it from the current file does not remove it from Git history. Set the connection string locally with User Secrets or in deployment configuration.

Run the new migration with `dotnet ef database update`. The migration adds `RefreshTokens`, storing SHA-256 hashes, expiration, revocation, and rotation linkage. It does not recreate existing tables.

## Authentication

Register with `POST /auth/register`, then use `POST /auth/login`. Both use JSON. Registration creates only a `Customer`; admin accounts cannot be created by this endpoint. Access tokens last 15 minutes. Send them as `Authorization: Bearer <access-token>`. Refresh tokens last 7 days, are stored only as hashes, and rotate on every `POST /auth/refresh`. Logout revokes the supplied refresh token. Existing MVC cookie authentication remains the default scheme.

Example login request:

```json
{"email":"customer@example.com","password":"ExamplePassword1!"}
```

Token response:

```json
{"success":true,"message":"Login successful","data":{"accessToken":"<jwt>","refreshToken":"<opaque-token>","accessTokenExpiresAt":"<utc-date>","refreshTokenExpiresAt":"<utc-date>","user":{"userId":1,"firstName":"Sam","lastName":"Customer","email":"customer@example.com","phoneNumber":"+10000000000"}},"errors":null}
```

## Endpoints

All endpoints consume and return JSON unless noted. Protected endpoints require a customer bearer token. Customer IDs are always taken from the token.

| Method | Path | Auth | Description |
|---|---|---|---|
| POST | `/auth/register` | No | Register customer; first/last name 2–80 chars, valid email, phone, password at least 10 chars |
| POST | `/auth/login` | No | Verify existing custom password hash and issue access/refresh tokens |
| POST | `/auth/refresh` | No | Rotate refresh token; body `{ "refreshToken": "..." }` |
| POST | `/auth/logout` | Customer | Revoke supplied refresh token; same body |
| GET | `/auth/me` | Customer | Current customer identity |
| GET | `/products` | No | Filters `search`, `categoryId`, `minPrice`, `maxPrice`, `available`, `sort`; `page` (1+) and `pageSize` (1–100). Sort values: `price`, `price-desc`, `name`, `newest` |
| GET | `/products/{id}` | No | Available product details, stock, image path, approved review summary |
| GET | `/products/featured` | No | Up to eight newest in-stock available products |
| GET | `/categories` | No | Categories and available product counts |
| GET | `/categories/{id}` | No | Category details |
| GET | `/categories/{id}/products` | No | Category products, paginated |
| GET | `/cart` | Customer | Cart lines and server-calculated subtotal/total |
| POST | `/cart/items` | Customer | `{ "productId": 12, "quantity": 1 }`; quantity 1–100 |
| PUT | `/cart/items/{id}` | Customer | `{ "quantity": 2 }`; validates availability and stock |
| DELETE | `/cart/items/{id}` | Customer | Remove owned line |
| DELETE | `/cart` | Customer | Clear own cart |
| GET | `/wishlist` | Customer | Own wishlist |
| POST | `/wishlist` | Customer | JSON integer product ID; duplicate entries conflict |
| DELETE | `/wishlist/{id}` | Customer | Remove owned item |
| POST | `/wishlist/{id}/move-to-cart` | Customer | Move one available unit into cart |
| GET | `/addresses` | Customer | Own addresses |
| GET | `/addresses/{id}` | Customer | Owned address details |
| POST | `/addresses` | Customer | Required city, subCity, specificAddress, phoneNumber; optional isDefault |
| PUT | `/addresses/{id}` | Customer | Update owned address; preserves legacy order address lock |
| DELETE | `/addresses/{id}` | Customer | Delete unless referenced by an order |
| POST | `/checkout` | Customer | `{ "addressId": 4, "paymentMethod": "Cash on Delivery" }`; supported values are `Cash on Delivery` and `Bank Transfer`; prices, stock, payment amount and order are calculated server-side |
| GET | `/orders` | Customer | Own orders, `page` and `pageSize` (max 100) |
| GET | `/orders/{id}` | Customer | Owned order, item snapshots, delivery snapshot and payment status |
| GET | `/reviews/my-reviews` | Customer | Own reviews and moderation status |
| POST | `/reviews` | Customer | `{ "productId": 12, "rating": 5, "comment": "..." }`; requires delivered and paid purchase |
| PUT | `/reviews/{id}` | Customer | Update own review; resets moderation to Pending |
| DELETE | `/reviews/{id}` | Customer | Delete own review |
| GET | `/profile` | Customer | Own non-sensitive profile |
| PUT | `/profile` | Customer | Update firstName, lastName, email and phoneNumber; email must be unique |

Checkout creates a pending payment record and never reports payment success. Order status remains controlled by the existing admin workflow.

## Response format

Successful responses use `{ "success": true, "message": "...", "data": ..., "errors": null }`. Errors use `{ "success": false, "message": "...", "data": null, "errors": ... }`. Validation errors return field-keyed arrays with HTTP 400. Other common statuses are 401, 403, 404, 409, and 500. DELETE operations that return no content use 204.

Example validation error:

```json
{"success":false,"message":"Validation failed","data":null,"errors":{"Quantity":["The field Quantity must be between 1 and 100."]}}
```

## Running and testing

Apply migrations with `dotnet ef database update`, then run `dotnet run`. Open `/swagger` to inspect and exercise the API. Build with `dotnet build`. This repository has no test project; database-backed authorization and endpoint behavior require a configured PostgreSQL instance and customer test data.
