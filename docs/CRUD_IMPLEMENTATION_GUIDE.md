# CRUD Implementation Guide

This document explains **every component implemented for the Products & Items RESTful CRUD solution**, organized layer by layer in Clean Architecture.

---

## 1. Domain Layer (`src/Domain`)

The Domain layer contains the core business models and rules with zero dependencies on frameworks or databases.

### 1.1 Entities (`src/Domain/Entities/`)
- **`Product.cs`**: Maps directly to `[dbo].[Product]`.
  - Properties: `Id`, `ProductName`, `CreatedBy`, `CreatedOn`, `ModifiedBy`, `ModifiedOn`, plus navigation collection `Items`.
  - Supports raising domain events (`AddDomainEvent`, `ClearDomainEvents`).
- **`Item.cs`**: Maps directly to `[dbo].[Item]`.
  - Properties: `Id`, `ProductId`, `Quantity`, plus navigation reference `Product`.
- **`AppUser.cs` & `RefreshToken.cs`**: Support JWT authentication, role-based access (`UserRole.User`, `UserRole.Admin`), refresh token rotation, and revocation (`IsExpired`, `IsRevoked`, `IsActive`).

### 1.2 Exceptions (`src/Domain/Exceptions/`)
Custom domain exceptions carry HTTP status codes so the API middleware can map them uniformly:
- `NotFoundException` (`404`) — Missing `Product`, `Item`, or `RefreshToken`.
- `ValidationException` (`400`) — Field-level FluentValidation failures.
- `ConflictException` (`409`) — Duplicate product name, username, or email.
- `UnauthorizedException` (`401`) — Invalid login credentials or expired/revoked refresh tokens.

### 1.3 Domain Events (`src/Domain/Events/`)
- `ProductCreatedEvent`, `ProductUpdatedEvent`, `ProductDeletedEvent` capture state transitions with UTC timestamps.

---

## 2. Application Layer (`src/Application`)

The Application layer implements all CRUD business logic without depending on EF Core or ASP.NET Core.

### 2.1 Common Models (`src/Application/Common/`)
- **`PaginationParams`**: Accepts `PageNumber` (default `1`), `PageSize` (default `10`, capped at `100`), `Search`, `SortBy`, and `SortDescending`.
- **`PagedResult<T>`**: Returns `Items`, `PageNumber`, `PageSize`, `TotalCount`, `TotalPages`, `HasPreviousPage`, and `HasNextPage`.
- **`ApiResponse<T>`**: Uniform success wrapper (`Success`, `Message`, `Data`, `TimestampUtc`).
- **`ErrorResponse`**: Uniform error payload (`StatusCode`, `Title`, `Message`, `TraceId`, `Errors`, `TimestampUtc`).

### 2.2 DTOs (`src/Application/DTOs/`)
- **Products**:
  - `ProductDto` (list summary including `ItemCount` and `TotalQuantity`)
  - `ProductDetailDto` (single product with nested `IReadOnlyList<ItemDto>`)
  - `CreateProductDto` (`ProductName` + optional initial `Items`)
  - `UpdateProductDto` (`ProductName`)
- **Items**:
  - `ItemDto` (`Id`, `ProductId`, `ProductName`, `Quantity`)
  - `CreateItemDto` (`ProductId`, `Quantity`)
  - `CreateProductItemDto` (`Quantity` for `POST /api/v1/products/{productId}/items`)
  - `UpdateItemDto` (`ProductId`, `Quantity`)
- **Auth**: `RegisterRequestDto`, `LoginRequestDto`, `RefreshTokenRequestDto`, `RevokeTokenRequestDto`, `AuthResponseDto`.

### 2.3 Validation (`src/Application/Validators/`)
FluentValidation rules enforce all input invariants before reaching services:
- `CreateProductValidator` & `UpdateProductValidator`: `ProductName` required, max length `255` (matching `NVARCHAR(255)`), and any nested initial item `Quantity > 0`.
- `CreateItemValidator` & `UpdateItemValidator`: `ProductId > 0`, `Quantity > 0`.
- `CreateProductItemValidator`: `Quantity > 0`.
- `RegisterRequestValidator`, `LoginRequestValidator`, `RefreshTokenRequestValidator`, `RevokeTokenRequestValidator`.

### 2.4 Object Mapping (`src/Application/Mapping/MappingProfile.cs`)
AutoMapper profile maps:
- `Product -> ProductDto` (computes `ItemCount` and `TotalQuantity`).
- `Product -> ProductDetailDto` (maps nested `Items`).
- `Item -> ItemDto` (projects `Product.ProductName` when included).

### 2.5 Services (`src/Application/Services/`)
- **`ProductService`**:
  - **Read (List)**: `GetProductsAsync` retrieves paginated/filtered/sorted products via `IUnitOfWork.Products.GetPagedAsync`.
  - **Read (Single)**: `GetProductByIdAsync` fetches product + items (`asNoTracking: true`) and throws `NotFoundException` if missing.
  - **Create**: `CreateProductAsync` trims `ProductName`, prevents duplicate names (`ConflictException`), populates `CreatedBy` (from `ICurrentUserService.Username`) and `CreatedOn` (from `IDateTimeProvider.UtcNow`), attaches optional initial `Item` entities, saves via `IUnitOfWork`, and raises `ProductCreatedEvent`.
  - **Update**: `UpdateProductAsync` loads tracked entity (`asNoTracking: false`), checks duplicate name excluding current `Id`, updates `ProductName`, `ModifiedBy`, and `ModifiedOn`, saves, and raises `ProductUpdatedEvent`.
  - **Delete**: `DeleteProductAsync` verifies existence, removes entity, saves, and raises `ProductDeletedEvent`.
- **`ItemService`**:
  - **Read (List)**: `GetItemsAsync` validates parent `productId` (if supplied) and returns paginated items.
  - **Read (Single)**: `GetItemByIdAsync` loads item with parent product name (`asNoTracking: true`).
  - **Create**: `CreateItemAsync` verifies parent `Product` exists before inserting the `Item`.
  - **Update**: `UpdateItemAsync` verifies item exists and validates target `ProductId` if reassigned.
  - **Delete**: `DeleteItemAsync` verifies item exists and removes it.
- **`AuthService`**:
  - Handles registration, login verification, refresh token rotation, reuse detection (revokes all user tokens if a revoked token is replayed), and explicit logout revocation.

---

## 3. Infrastructure Layer (`src/Infrastructure`)

### 3.1 EF Core Entity Configurations (`src/Infrastructure/Data/Configurations/`)
- `ProductConfiguration`: Maps `Product` to `[dbo].[Product]` with exact SQL types (`nvarchar(255)`, `nvarchar(100)`, `datetime`), adds indexes `IX_Product_ProductName` and `IX_Product_CreatedOn`, and configures cascade delete to `Item`.
- `ItemConfiguration`: Maps `Item` to `[dbo].[Item]`, indexes `ProductId` (`IX_Item_ProductId`).
- `AppUserConfiguration` & `RefreshTokenConfiguration`: Map auth tables with unique indexes on `Username`, `Email`, and `Token`.

### 3.2 Repositories & Unit of Work (`src/Infrastructure/Data/`)
- **`GenericRepository<T>`**: Provides reusable `GetByIdAsync`, `GetAllAsync`, `FindAsync`, `AddAsync`, `Update`, and `Remove`.
- **`ProductRepository`**:
  - Uses `.AsNoTracking()` for all read queries (`GetPagedAsync`, `GetByIdWithItemsAsync(..., asNoTracking: true)`, `ExistsByNameAsync`, `ExistsAsync`).
  - Supports case-insensitive search on `ProductName` and sorting by `id`, `productname`, or `createdon`.
- **`ItemRepository`**:
  - Uses `.AsNoTracking()` for read queries, supports optional `productId` filtering, search by product name, and sorting by `id`, `quantity`, or `productid`.
- **`UnitOfWork`**: Exposes all repositories sharing a single `ApplicationDbContext` instance and commits transactions via `SaveChangesAsync`.

### 3.3 Identity, Logging & Seeding
- **`PasswordHasher`**: Uses PBKDF2-SHA256 (100,000 iterations, random 16-byte salt, constant-time verification).
- **`TokenService`**: Signs short-lived JWTs with HMAC-SHA256 and generates 64-byte cryptographically random refresh tokens.
- **`SerilogConfiguration`**: Logs structured JSON/console events and rolling daily files under `logs/`.
- **`DbInitializer`**: Automatically seeds default `admin` and `standarduser` accounts plus sample products/items when the database is empty.

---

## 4. API Layer (`src/API`)

### 4.1 Controllers (`src/API/Controllers/v1/`)
All endpoints use URL-segment API versioning (`/api/v1/...`) and return standardized `ApiResponse<T>` envelopes:
- **`ProductsController`**:
  - `GET /api/v1/products`
  - `GET /api/v1/products/{id}`
  - `POST /api/v1/products` (returns `201 Created` with `Location` header)
  - `PUT /api/v1/products/{id}`
  - `DELETE /api/v1/products/{id}` (`[Authorize(Roles = "Admin")]`, returns `204 NoContent`)
  - `GET /api/v1/products/{productId}/items` (nested resource relationship endpoint)
  - `POST /api/v1/products/{productId}/items`
- **`ItemsController`**:
  - `GET /api/v1/items`
  - `GET /api/v1/items/{id}`
  - `POST /api/v1/items`
  - `PUT /api/v1/items/{id}`
  - `DELETE /api/v1/items/{id}` (`[Authorize(Roles = "Admin")]`, returns `204 NoContent`)
- **`AuthController`**: `register`, `login`, `refresh`, `revoke`.

### 4.2 Cross-Cutting Filters & Middleware
- **`ValidationFilter`** (`src/API/Filters/ValidationFilter.cs`): Intercepts controller actions, resolves `IValidator<T>` for each DTO parameter, and throws `Domain.Exceptions.ValidationException` on failure.
- **`ExceptionHandlingMiddleware`** (`src/API/Middleware/ExceptionHandlingMiddleware.cs`): Catches domain and unexpected exceptions, logs them with `TraceId`, and returns consistent JSON `ErrorResponse`.
- **`SecurityHeadersMiddleware`** (`src/API/Middleware/SecurityHeadersMiddleware.cs`): Adds `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, and `X-XSS-Protection`.
- **Response Compression**: Brotli & Gzip compression registered in `ServiceCollectionExtensions`.

---

## 5. Testing Strategy (`tests/`)

- **`tests/Application.Tests`**: Unit tests using **xUnit**, **Moq**, and **FluentAssertions** covering `ProductService`, `ItemService`, `AuthService`, and FluentValidation validators.
- **`tests/Infrastructure.Tests`**: Repository and `UnitOfWork` tests using **EF Core InMemory** verifying pagination, search, sorting, `AsNoTracking()`, and atomic saves.
- **`tests/API.Tests`**: End-to-end HTTP integration tests using **`WebApplicationFactory<Program>`** verifying authentication, refresh token rotation, token reuse detection, full Product/Item CRUD lifecycle, validation error responses, and role-based authorization (`403 Forbidden` for non-Admin `DELETE`, `204 NoContent` for Admin `DELETE`).
