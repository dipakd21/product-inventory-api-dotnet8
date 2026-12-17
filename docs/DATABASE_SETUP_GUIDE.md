# Database Setup Guide (SQL Server & Entity Framework Core)

This guide lists the **exact database-related steps** you need to perform to set up SQL Server and run the API locally or with Docker.

---

## Overview of Tables Created

1. **`[dbo].[Product]`** — Matches the assessment specification (`Id`, `ProductName`, `CreatedBy`, `CreatedOn`, `ModifiedBy`, `ModifiedOn`).
2. **`[dbo].[Item]`** — Matches the assessment specification (`Id`, `ProductId` FK to `Product(Id)`, `Quantity`).
3. **`[dbo].[AppUser]`** — Stores registered users, password hashes, and roles (`Admin`, `User`).
4. **`[dbo].[RefreshToken]`** — Persists rotating refresh tokens for JWT authentication.

---

## Choose Your Database Option

### Option A: Windows LocalDB (Recommended for Quick Local Development)

LocalDB (`MSSQLLocalDB`) is already installed with Visual Studio on Windows.

1. **Start the LocalDB instance** (run in PowerShell):
   ```powershell
   sqllocaldb start MSSQLLocalDB
   ```
2. **Verify the connection string** in `src/API/appsettings.Development.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=ProductInventoryDb;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
3. **Create the database tables** using **either** the SQL script or EF Core Migrations:
   - **Method 1 — Run the SQL script (`scripts/init-database.sql`)**:
     - Open **SQL Server Management Studio (SSMS)** or **Azure Data Studio**, connect to `(localdb)\MSSQLLocalDB`, open `scripts/init-database.sql`, and execute it.
     - *Or* run via `sqlcmd`:
       ```powershell
       sqlcmd -S "(localdb)\MSSQLLocalDB" -i "scripts\init-database.sql"
       ```
   - **Method 2 — Apply EF Core Migrations via CLI**:
     ```powershell
     dotnet tool install --global dotnet-ef
     dotnet ef database update --project src/Infrastructure/Infrastructure.csproj --startup-project src/API/API.csproj
     ```
4. **Run the API**:
   ```powershell
   dotnet run --project src/API/API.csproj
   ```
   On startup, `DbInitializer` automatically seeds:
   - Admin user: `admin` / `Admin@123`
   - Standard user: `standarduser` / `User@123`
   - Sample `Product` and `Item` records (only if tables are empty).

---

### Option B: SQL Server Express / Developer Edition (On Your Machine)

1. Ensure the SQL Server Windows service is running (`services.msc` -> **SQL Server (SQLEXPRESS)** or **SQL Server (MSSQLSERVER)**).
2. Open `src/API/appsettings.Development.json` and update `DefaultConnection`:
   - **For SQL Express (Windows Auth)**:
     ```json
     "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=ProductInventoryDb;Trusted_Connection=True;TrustServerCertificate=True;"
     ```
   - **For Default Instance (SQL Auth)**:
     ```json
     "DefaultConnection": "Server=localhost;Database=ProductInventoryDb;User Id=sa;Password=YourStrongPassword;TrustServerCertificate=True;"
     ```
3. Run `scripts/init-database.sql` in SSMS against your instance (or run `dotnet ef database update` as shown in Option A).
4. Start the API (`dotnet run --project src/API/API.csproj`).

---

### Option C: Docker Compose (SQL Server 2022 + API Container)

If you have Docker Desktop installed, you do **not** need to configure SQL Server manually:

1. Start both containers:
   ```powershell
   docker compose up --build -d
   ```
2. Wait ~20 seconds for SQL Server health check to pass. The API container automatically runs EF Core migrations and seeds initial data on startup.
3. Access Swagger UI at `http://localhost:8080/swagger`.
4. To connect from SSMS to the containerized SQL Server:
   - **Server**: `localhost,1433`
   - **Login**: `sa`
   - **Password**: `StrongSqlPassword!2026` (or the value of `SA_PASSWORD` in your environment).

---

### Option D: MySQL 8.0 + MySQL Workbench (Dual-Provider Code-First Support)

The solution supports **MySQL** out of the box alongside SQL Server via `Pomelo.EntityFrameworkCore.MySql`.

1. **Create the empty schema in MySQL Workbench** (or let EF Core create it):
   - Open your MySQL connection (`127.0.0.1:3306`) and run:
     ```sql
     CREATE DATABASE IF NOT EXISTS product_inventory_db;
     ```
2. **Switch `src/API/appsettings.Development.json` to MySQL**:
   ```json
   {
     "DatabaseProvider": "MySql",
     "ConnectionStrings": {
       "DefaultConnection": "Server=127.0.0.1;Port=3306;Database=product_inventory_db;Uid=root;Pwd=YOUR_MYSQL_PASSWORD;"
     }
   }
   ```
3. **Run the API**:
   ```powershell
   dotnet run --project src/API/API.csproj
   ```
   On startup, `EnsureCreatedAsync()` automatically creates `Product`, `Item`, `AppUser`, and `RefreshToken` (including foreign keys and indexes) via EF Core Code-First, and `DbInitializer` seeds the default users and sample products.
   *(If you prefer running DDL manually in MySQL Workbench first, execute `scripts/init-mysql.sql`.)*

---

## Important Note About EF Core Migrations vs. Manual SQL Script

The startup helper (`ApplicationBuilderExtensions.InitializeDatabaseAsync`) calls `dbContext.Database.MigrateAsync()` for relational providers:
- **If you use EF Core Migrations** (`dotnet ef database update` or Docker startup), EF Core creates the `__EFMigrationsHistory` table and applies the migration cleanly.
- **If you ran `scripts/init-database.sql` manually first**, SQL Server already has `[dbo].[Product]`, `[dbo].[Item]`, `[dbo].[AppUser]`, and `[dbo].[RefreshToken]`, so running `MigrateAsync()` later on an existing non-migration database would fail with `"There is already an object named 'Product'"`.
- **Recommendation**: Choose **one** method per database:
  - Use **EF Core Migrations** (`dotnet ef database update` / automatic `MigrateAsync` on startup) when letting the app manage schema creation, **OR**
  - Use `scripts/init-database.sql` if your DBA provisions schemas manually (in which case, remove or skip `MigrateAsync()` if `__EFMigrationsHistory` is not used).

---

## Verifying the Database Setup

1. Run the following query in SSMS / `sqlcmd`:
   ```sql
   USE ProductInventoryDb;
   SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES ORDER BY TABLE_NAME;
   SELECT * FROM dbo.Product;
   SELECT * FROM dbo.Item;
   SELECT Id, Username, Email, Role, IsActive FROM dbo.AppUser;
   ```
2. Open Swagger UI (`/swagger`):
   - Call `POST /api/v1/auth/login` with `admin` / `Admin@123`.
   - Copy `data.accessToken`.
   - Click **Authorize** in Swagger UI and paste the token.
   - Test `GET /api/v1/products`, `POST /api/v1/products`, `PUT /api/v1/products/{id}`, `POST /api/v1/products/{productId}/items`, and `DELETE /api/v1/products/{id}`.
