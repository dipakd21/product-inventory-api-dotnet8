# Product & Inventory RESTful Backend API (.NET 8)

A production-ready, Clean Architecture RESTful Web API built with **.NET 8**, **ASP.NET Core Web API**, **Entity Framework Core**, **SQL Server**, **JWT Authentication with Refresh Token Rotation**, **FluentValidation**, **Serilog**, **Swagger/OpenAPI**, and **Docker**.

---

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Database Schema](#database-schema)
- [Authentication Flow (High Level)](#authentication-flow-high-level)
- [RESTful API Endpoints (v1)](#restful-api-endpoints-v1)
- [Performance & Security Measures](#performance--security-measures)
- [Environment Setup (High Level)](#environment-setup-high-level)
- [Deployment Procedures (Docker & Production)](#deployment-procedures-docker--production)
- [Detailed Documentation](#detailed-documentation)

---

## Architecture Overview

The solution follows **Clean Architecture** with strict inward dependency flow:

```
API  --->  Application  --->  Domain
 ^              ^
 |              |
 +---- Infrastructure --------+
```

- **Domain (`src/Domain`)**: Enterprise entities (`Product`, `Item`, `AppUser`, `RefreshToken`), enums (`UserRole`), domain events, and domain exceptions (`NotFoundException`, `ValidationException`, `ConflictException`, `UnauthorizedException`). Zero external dependencies.
- **Application (`src/Application`)**: Use-case orchestration (`ProductService`, `ItemService`, `AuthService`), DTOs, AutoMapper profiles, FluentValidation validators, repository/service interfaces, and pagination/response envelopes.
- **Infrastructure (`src/Infrastructure`)**: EF Core `ApplicationDbContext`, entity configurations matching `[dbo].[Product]` and `[dbo].[Item]`, repositories (`AsNoTracking()` for reads), Unit of Work, PBKDF2 password hashing, JWT & refresh token generation, and Serilog configuration.
- **API (`src/API`)**: Versioned controllers (`/api/v1/...`), `ValidationFilter`, `ExceptionHandlingMiddleware`, `SecurityHeadersMiddleware`, Swagger/OpenAPI with JWT Bearer support, response compression, CORS, and health checks.

---

## Tech Stack

- **Framework**: .NET 8 / C# 12
- **Web API**: ASP.NET Core Web API with `Asp.Versioning.Mvc`
- **Database**: Microsoft SQL Server + Entity Framework Core 8
- **Authentication**: JWT Bearer Access Tokens + Refresh Token Rotation + RBAC (`Admin`, `User`)
- **Validation**: FluentValidation (`IValidator<T>`) via `ValidationFilter`
- **Object Mapping**: AutoMapper
- **Logging**: Serilog (Console + rolling daily log files)
- **Documentation**: Swagger / OpenAPI (Swashbuckle) with XML doc comments
- **Testing**: xUnit, Moq, FluentAssertions, `WebApplicationFactory`
- **Containerization**: Multi-stage `Dockerfile` + `docker-compose.yml` (API + SQL Server 2022)

---

## Project Structure

```
├── src/
│   ├── API/
│   │   ├── Controllers/v1/          # AuthController, ProductsController, ItemsController
│   │   ├── Extensions/              # ServiceCollectionExtensions, ApplicationBuilderExtensions
│   │   ├── Filters/                 # ValidationFilter
│   │   ├── Middleware/              # ExceptionHandlingMiddleware, SecurityHeadersMiddleware
│   │   ├── Services/                # CurrentUserService
│   │   ├── Program.cs
│   │   └── appsettings.json
│   ├── Application/
│   │   ├── Common/                  # ApiResponse<T>, ErrorResponse, PagedResult<T>, PaginationParams
│   │   ├── DTOs/                    # Auth, Products, Items DTOs
│   │   ├── Interfaces/              # Service, Repository, and UnitOfWork contracts
│   │   ├── Mapping/                 # AutoMapper MappingProfile
│   │   ├── Services/                # ProductService, ItemService, AuthService
│   │   └── Validators/              # FluentValidation rules for all request DTOs
│   ├── Domain/
│   │   ├── Entities/                # Product, Item, AppUser, RefreshToken
│   │   ├── Enums/                   # UserRole
│   │   ├── Events/                  # ProductCreatedEvent, ProductUpdatedEvent, ProductDeletedEvent
│   │   └── Exceptions/              # DomainException hierarchy
│   └── Infrastructure/
│       ├── Data/
│       │   ├── Configurations/      # Fluent API table/column/index configurations
│       │   ├── Repositories/        # ProductRepository, ItemRepository, UserRepository, RefreshTokenRepository
│       │   ├── ApplicationDbContext.cs
│       │   ├── ApplicationDbContextFactory.cs
│       │   ├── DbInitializer.cs
│       │   └── UnitOfWork.cs
│       ├── Identity/                # JwtSettings, TokenService, PasswordHasher
│       ├── Logging/                 # SerilogConfiguration
│       └── Services/                # DateTimeProvider
├── tests/
│   ├── API.Tests/                   # Integration tests with WebApplicationFactory
│   ├── Application.Tests/           # Unit tests with xUnit and Moq
│   └── Infrastructure.Tests/        # Repository and UnitOfWork tests with EF Core InMemory
├── docs/
│   ├── CRUD_IMPLEMENTATION_GUIDE.md # Detailed explanation of every CRUD component
│   └── DATABASE_SETUP_GUIDE.md      # Step-by-step SQL Server setup instructions
├── scripts/
│   └── init-database.sql            # SQL Server DDL script for tables & indexes
├── Dockerfile
├── docker-compose.yml
└── ProductApi.sln
```

---

## Database Schema

Matches the required assessment schema:

- **`[dbo].[Product]`**: `Id` (PK, Identity), `ProductName` (`NVARCHAR(255)`), `CreatedBy` (`NVARCHAR(100)`), `CreatedOn` (`DATETIME`), `ModifiedBy` (`NVARCHAR(100)`), `ModifiedOn` (`DATETIME`)
- **`[dbo].[Item]`**: `Id` (PK, Identity), `ProductId` (FK -> `Product(Id)`), `Quantity` (`INT`)
- **`[dbo].[AppUser]` & `[dbo].[RefreshToken]`**: Persist user credentials, roles, and rotating refresh tokens.

---

## Authentication Flow (High Level)

1. **Register (`POST /api/v1/auth/register`)** or **Login (`POST /api/v1/auth/login`)**:
   - Credentials are verified against PBKDF2-SHA256 password hashes.
   - The API issues a **short-lived JWT Access Token** (15 minutes) and a **cryptographically random Refresh Token** (7 days, stored in `[dbo].[RefreshToken]`).
2. **Authenticated Requests**:
   - Clients send `Authorization: Bearer <access_token>`.
   - `DELETE` operations require the `Admin` role (`[Authorize(Roles = "Admin")]`).
3. **Refresh Token Rotation (`POST /api/v1/auth/refresh`)**:
   - Submitting an active refresh token revokes it (`RevokedAt`, `ReplacedByToken`) and returns a brand-new Access Token + Refresh Token pair.
   - Reusing an already-revoked refresh token is treated as potential token theft and immediately revokes all active refresh tokens for that user.
4. **Revocation / Logout (`POST /api/v1/auth/revoke`)**:
   - Explicitly revokes the active refresh token.

### Default Seeded Accounts (Development / Initial Startup)

| Role  | Username       | Email                    | Password    |
| ----- | -------------- | ------------------------ | ----------- |
| Admin | `admin`        | `admin@productapi.local` | `Admin@123` |
| User  | `standarduser` | `user@productapi.local`  | `User@123`  |

---

## RESTful API Endpoints (v1)

### Auth (`/api/v1/auth`)
| Method | Endpoint   | Auth      | Description |
| ------ | ---------- | --------- | ----------- |
| POST   | `/register` | Anonymous | Register a new `User` account |
| POST   | `/login`    | Anonymous | Authenticate and receive JWT + refresh token |
| POST   | `/refresh`  | Anonymous | Rotate refresh token and issue new tokens |
| POST   | `/revoke`   | Bearer    | Revoke an active refresh token |

### Products (`/api/v1/products`)
| Method | Endpoint               | Auth         | Description |
| ------ | ---------------------- | ------------ | ----------- |
| GET    | `/`                    | Bearer       | Paginated, searchable, sortable product list |
| GET    | `/{id}`                | Bearer       | Get single product with its items |
| POST   | `/`                    | Bearer       | Create a product (with optional initial items) |
| PUT    | `/{id}`                | Bearer       | Update product details |
| DELETE | `/{id}`                | Admin        | Delete product and cascade-delete its items |
| GET    | `/{productId}/items`   | Bearer       | Get paginated items belonging to a product |
| POST   | `/{productId}/items`   | Bearer       | Add a new item to a product |

### Items (`/api/v1/items`)
| Method | Endpoint | Auth   | Description |
| ------ | -------- | ------ | ----------- |
| GET    | `/`      | Bearer | Paginated items list (optional `productId` filter) |
| GET    | `/{id}`  | Bearer | Get single item with product name |
| POST   | `/`      | Bearer | Create an item linked to an existing product |
| PUT    | `/{id}`  | Bearer | Update item's product link or quantity |
| DELETE | `/{id}`  | Admin  | Delete an item |

---

## Performance & Security Measures

- **Read Query Optimization**: `AsNoTracking()` on all read-only queries in `ProductRepository`, `ItemRepository`, and `UserRepository`.
- **SQL Server Indexing**: Indexes on `Product(ProductName)`, `Product(CreatedOn)`, `Item(ProductId)`, `AppUser(Username)`, `AppUser(Email)`, and `RefreshToken(Token)`.
- **Pagination**: All collection endpoints return `PagedResult<T>` (default `PageSize = 10`, max `100`).
- **Response Compression**: Brotli & Gzip compression enabled for HTTPS and HTTP responses.
- **Async/Await**: End-to-end async execution with `CancellationToken` propagation.
- **Security Headers & TLS**: `SecurityHeadersMiddleware` (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`), HSTS, HTTPS redirection, CORS allowlist, and Kestrel configured for TLS 1.2 / 1.3.

---

## Environment Setup (High Level)

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (LocalDB, SQL Server Express, SQL Server 2022, or Docker)

### Run Locally
```bash
# 1. Restore & build
dotnet build ProductApi.sln

# 2. Run unit & integration tests
dotnet test ProductApi.sln

# 3. Run the API
dotnet run --project src/API/API.csproj
```
Open Swagger UI at `http://localhost:5000/swagger` (or `https://localhost:7001/swagger`).

---

## Deployment Procedures (Docker & Production)

### Run with Docker Compose
```bash
docker compose up --build -d
```
- API & Swagger UI: `http://localhost:8080/swagger`
- Health Check: `http://localhost:8080/health`
- SQL Server 2022: `localhost,1433`

### Production Checklist
1. Override `JwtSettings__SecretKey` with a 64+ character cryptographically random secret via environment variables or a secret manager.
2. Override `ConnectionStrings__DefaultConnection` and `SA_PASSWORD`.
3. Configure `CorsSettings__AllowedOrigins` with your exact frontend origin(s).
4. Set `EnableHttpsRedirection=true` behind a TLS-terminating reverse proxy or load balancer.

---

## Detailed Documentation

- **[CRUD Implementation Guide](docs/CRUD_IMPLEMENTATION_GUIDE.md)** — Detailed walkthrough of every component implemented for the CRUD API.
- **[Database Setup Guide](docs/DATABASE_SETUP_GUIDE.md)** — Step-by-step guide for creating and verifying the SQL Server database.
