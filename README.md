# Online Shop — Backend API

ASP.NET Core 10 REST API backed by **MariaDB**, using **Dapper** for data access and **JWT Bearer** tokens for authentication.

---

## Table of Contents

1. [Prerequisites & Installation](#1-prerequisites--installation)
2. [Configuration](#2-configuration)
3. [Database Setup](#3-database-setup)
4. [Build & Run](#4-build--run)
5. [Deployment Build](#5-deployment-build)
6. [Database Schema](#6-database-schema)
7. [API Reference](#7-api-reference)

---

## 1. Prerequisites & Installation

### .NET 10 SDK (build + run from source)

Download from the official page: <https://dotnet.microsoft.com/download/dotnet/10.0>

| OS | Package |
|---|---|
| Windows | `.exe` installer or `winget install Microsoft.DotNet.SDK.10` |
| macOS | `.pkg` installer or `brew install --cask dotnet-sdk` |
| Linux (Debian/Ubuntu) | See snippet below |

```bash
# Debian / Ubuntu
wget https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/packages-microsoft-prod.deb -O pkg.deb
sudo dpkg -i pkg.deb && rm pkg.deb
sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0
```

Verify: `dotnet --version` should print `10.x.x`.

### .NET 10 Runtime only (production server — no SDK needed)

```bash
# Windows (winget)
winget install Microsoft.DotNet.Runtime.10

# Debian / Ubuntu
sudo apt-get install -y aspnetcore-runtime-10.0
```

### MariaDB

Install MariaDB 10.6+ (or MySQL 8+). The easiest cross-platform option:

```bash
# Ubuntu / Debian
sudo apt-get install -y mariadb-server
sudo systemctl enable --now mariadb

# Windows — download from https://mariadb.org/download/
```

---

## 2. Configuration

The app reads configuration from two layered files (later overrides earlier):

| File | Committed? | Purpose |
|---|---|---|
| `appsettings.json` | ✅ Yes | Defaults, logging, JWT placeholders |
| `appsettings.Local.json` | ❌ No (gitignored) | Your real credentials |

**Setup:**

```bash
cp appsettings.Local.json.example appsettings.Local.json
```

Then edit `appsettings.Local.json`:

```json
{
  "ConnectionStrings": {
    "MariaDb": "Server=localhost;Port=3306;Database=online_shop;User=root;Password=YOUR_PASSWORD;"
  }
}
```

You can also override the JWT secret in this file:

```json
{
  "ConnectionStrings": {
    "MariaDb": "..."
  },
  "Jwt": {
    "Secret": "a-long-random-secret-at-least-32-chars"
  }
}
```

---

## 3. Database Setup

Run the seed script once against your MariaDB instance to create the schema:

```bash
mysql -u root -p < Data/Seed.sql
```

> [!NOTE]
> The **admin account** (`admin` / `admin`) is seeded automatically at first startup by `Program.cs` using a BCrypt hash — it is **not** in `Seed.sql`.

---

## 4. Build & Run

```bash
# Restore NuGet packages
dotnet restore

# Run in development mode (Swagger UI enabled at /swagger)
dotnet run
```

The API listens on `http://localhost:5000` by default (check the console output for the exact URL).  
Swagger UI is available at `http://localhost:5000/swagger` in Development mode.

---

## 5. Deployment Build

### Publish a self-contained executable

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -o ./publish
```

Replace `linux-x64` with your target RID (`win-x64`, `osx-x64`, `linux-arm64`, …).  
The `./publish` folder contains everything needed — copy it to the server and run:

```bash
./OnlineShopAssignement
```

### Publish a framework-dependent binary (smaller, requires runtime on server)

```bash
dotnet publish -c Release -o ./publish
```

Then on the server:

```bash
dotnet ./publish/OnlineShopAssignement.dll
```

### Environment variable for production mode

```bash
export ASPNETCORE_ENVIRONMENT=Production
```

> [!IMPORTANT]
> In Production, Swagger UI is disabled. Make sure `appsettings.Local.json` (or environment variables) supply a real `ConnectionStrings:MariaDb` and a strong `Jwt:Secret` before deploying.

### Overriding config via environment variables (CI/CD / containers)

ASP.NET Core maps environment variables using `__` as a separator:

```bash
export ConnectionStrings__MariaDb="Server=db;Port=3306;Database=online_shop;User=app;Password=secret;"
export Jwt__Secret="your-production-secret"
```

---

## 6. Database Schema

```
Customers ──< Carts ──< CartItems >── Products
                                           ^
Orders ──< OrderItems >────────────────────┘
```

### `Customers`

| Column | Type | Notes |
|---|---|---|
| `Id` | INT PK AUTO_INCREMENT | |
| `Username` | VARCHAR(100) UNIQUE | |
| `PasswordHash` | VARCHAR(255) | BCrypt |
| `Role` | ENUM(`Customer`, `Admin`) | Default: `Customer` |
| `CreatedAt` | DATETIME | Default: now |

### `Products`

| Column | Type | Notes |
|---|---|---|
| `Id` | INT PK AUTO_INCREMENT | |
| `Name` | VARCHAR(200) | |
| `Description` | TEXT | |
| `Price` | DECIMAL(10,2) | |
| `StockQuantity` | INT | Default: 0 |
| `ImageUrl` | VARCHAR(500) NULL | Relative path e.g. `/images/products/uuid.jpg` |

### `Carts`

| Column | Type | Notes |
|---|---|---|
| `Id` | INT PK AUTO_INCREMENT | |
| `CustomerId` | INT FK UNIQUE | One cart per customer |
| `CreatedAt` | DATETIME | |

### `CartItems`

| Column | Type | Notes |
|---|---|---|
| `Id` | INT PK AUTO_INCREMENT | |
| `CartId` | INT FK → Carts | CASCADE DELETE |
| `ProductId` | INT FK → Products | CASCADE DELETE |
| `Quantity` | INT | Default: 1 |

Unique constraint on `(CartId, ProductId)`.

### `Orders`

| Column | Type | Notes |
|---|---|---|
| `Id` | INT PK AUTO_INCREMENT | |
| `CustomerId` | INT FK → Customers | |
| `IdempotencyKey` | VARCHAR(100) UNIQUE | Client-supplied UUID |
| `Status` | ENUM(`Pending`, `Confirmed`, `Cancelled`) | Default: `Confirmed` |
| `TotalPrice` | DECIMAL(10,2) | |
| `CreatedAt` | DATETIME | |

### `OrderItems`

| Column | Type | Notes |
|---|---|---|
| `Id` | INT PK AUTO_INCREMENT | |
| `OrderId` | INT FK → Orders | CASCADE DELETE |
| `ProductId` | INT FK → Products | |
| `Quantity` | INT | |
| `UnitPrice` | DECIMAL(10,2) | Price at time of order |

---

## 7. API Reference

All endpoints (except `/api/auth/*`) require a JWT Bearer token:

```
Authorization: Bearer <token>
```

Tokens are obtained from `POST /api/auth/login`.

---

### Auth — `POST /api/auth/register`

Register a new customer account.

**Body** (`application/json`)
```json
{ "username": "alice", "password": "secret" }
```

| Status | Meaning |
|---|---|
| `201` | Account created |
| `409` | Username already taken |

---

### Auth — `POST /api/auth/login`

Authenticate and receive a JWT token.

**Body** (`application/json`)
```json
{ "username": "alice", "password": "secret" }
```

**Response `200`**
```json
{ "token": "eyJ...", "username": "alice", "role": "Customer" }
```

| Status | Meaning |
|---|---|
| `200` | OK — token returned |
| `401` | Invalid credentials |

---

### Products — `GET /api/products`

List all products. 🔒 Any authenticated user.

**Response `200`** — array of:
```json
[{ "id": 1, "name": "...", "description": "...", "price": 9.99, "stockQuantity": 42, "imageUrl": "/images/products/uuid.jpg" }]
```

---

### Products — `GET /api/products/{id}`

Get a single product by ID. 🔒 Any authenticated user.

| Status | Meaning |
|---|---|
| `200` | Product returned |
| `404` | Not found |

---

### Products — `POST /api/products`

Create a new product. 🔒 **Admin only**. Send as `multipart/form-data`.

**Form fields**

| Field | Type | Required |
|---|---|---|
| `Name` | string | ✅ |
| `Description` | string | ✅ |
| `Price` | decimal | ✅ (> 0) |
| `StockQuantity` | int | ✅ (≥ 0) |
| `image` | file | ❌ (jpg/jpeg/png/webp/gif, max 5 MB) |

| Status | Meaning |
|---|---|
| `201` | Created — product returned |
| `400` | Validation error |

---

### Products — `PUT /api/products/{id}/image`

Upload or replace a product's image. 🔒 **Admin only**. Send as `multipart/form-data`.

**Form fields**

| Field | Type | Required |
|---|---|---|
| `image` | file | ✅ (jpg/jpeg/png/webp/gif, max 5 MB) |

**Response `200`**
```json
{ "id": 1, "imageUrl": "/images/products/uuid.jpg" }
```

| Status | Meaning |
|---|---|
| `200` | Image updated |
| `400` | Invalid file |
| `404` | Product not found |

---

### Products — `DELETE /api/products/{id}`

Delete a product (and its image file). 🔒 **Admin only**.

| Status | Meaning |
|---|---|
| `204` | Deleted |
| `404` | Not found |

---

### Stock — `GET /api/stock`

List all products with their current stock quantity. 🔒 Any authenticated user.

**Response `200`** — array of:
```json
[{ "id": 1, "name": "Widget", "price": 9.99, "stockQuantity": 42 }]
```

---

### Cart — `GET /api/cart`

View the authenticated customer's cart. 🔒 Any authenticated user.

**Response `200`**
```json
{
  "id": 3,
  "items": [
    { "id": 7, "productId": 1, "productName": "Widget", "unitPrice": 9.99, "quantity": 2, "subtotal": 19.98 }
  ],
  "total": 19.98
}
```

Returns `{ "message": "Cart is empty.", "items": [] }` if no items.

---

### Cart — `POST /api/cart/items`

Add a product to the cart (or increase quantity if already present). 🔒 Any authenticated user.

**Body** (`application/json`)
```json
{ "productId": 1, "quantity": 2 }
```

| Status | Meaning |
|---|---|
| `200` | Updated cart returned |
| `400` | Invalid quantity / insufficient stock |
| `404` | Product not found |

---

### Cart — `PUT /api/cart/items/{itemId}`

Update the quantity of a specific cart item. 🔒 Any authenticated user.

**Body** (`application/json`)
```json
{ "quantity": 5 }
```

| Status | Meaning |
|---|---|
| `200` | Updated cart returned |
| `400` | Invalid quantity |
| `404` | Item not found |

---

### Cart — `DELETE /api/cart/items/{itemId}`

Remove a specific item from the cart. 🔒 Any authenticated user.

| Status | Meaning |
|---|---|
| `204` | Removed |
| `404` | Item not found |

---

### Cart — `DELETE /api/cart`

Clear all items from the cart. 🔒 Any authenticated user.

| Status | Meaning |
|---|---|
| `204` | Cart cleared |
| `404` | Cart not found |

---

### Orders — `POST /api/orders`

Place an order from the current cart. 🔒 Any authenticated user.

Requires the **`Idempotency-Key`** header (a UUID) to prevent duplicate submissions.

```
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
```

**Response `201`**
```json
{
  "id": 10,
  "status": "Confirmed",
  "totalPrice": 29.97,
  "createdAt": "2026-11-28T12:00:00Z",
  "items": [
    { "productId": 1, "productName": "Widget", "quantity": 3, "unitPrice": 9.99, "subtotal": 29.97 }
  ]
}
```

| Status | Meaning |
|---|---|
| `201` | Order placed |
| `400` | Cart empty / missing header |
| `409` | Duplicate `Idempotency-Key` |

---

### Orders — `GET /api/orders`

List all orders (all customers). 🔒 Any authenticated user.

---

### Orders — `GET /api/orders/my`

List only the authenticated customer's own orders. 🔒 Any authenticated user.

---

### Orders — `GET /api/orders/{id}`

Get full detail of a single order. 🔒 Any authenticated user.

| Status | Meaning |
|---|---|
| `200` | Order returned |
| `404` | Not found |

---

## Static Files

Product images are served as static files from `wwwroot/images/products/`.  
A URL like `/images/products/abc123.jpg` is directly accessible via the web server.
