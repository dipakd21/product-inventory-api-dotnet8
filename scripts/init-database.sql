-- ============================================================================
-- Product & Inventory RESTful API - SQL Server Database Initialization Script
-- Matches the Assessment Schema + Authentication/Refresh Token Tables + Indexes
-- ============================================================================

IF DB_ID(N'ProductInventoryDb') IS NULL
BEGIN
    CREATE DATABASE [ProductInventoryDb];
END
GO

USE [ProductInventoryDb];
GO

-- 1. Product Table (Exact Assessment Schema)
IF OBJECT_ID(N'[dbo].[Product]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Product]
    (
        [Id]          INT            NOT NULL PRIMARY KEY IDENTITY(1,1),
        [ProductName] NVARCHAR(255)  NOT NULL,
        [CreatedBy]   NVARCHAR(100)  NOT NULL,
        [CreatedOn]   DATETIME       NOT NULL,
        [ModifiedBy]  NVARCHAR(100)  NULL,
        [ModifiedOn]  DATETIME       NULL
    );

    CREATE NONCLUSTERED INDEX [IX_Product_ProductName]
        ON [dbo].[Product] ([ProductName]);

    CREATE NONCLUSTERED INDEX [IX_Product_CreatedOn]
        ON [dbo].[Product] ([CreatedOn]);
END
GO

-- 2. Item Table (Exact Assessment Schema with Cascade Delete for Product Removal)
IF OBJECT_ID(N'[dbo].[Item]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Item]
    (
        [Id]        INT NOT NULL PRIMARY KEY IDENTITY(1,1),
        [ProductId] INT NOT NULL CONSTRAINT [FK_Item_Product_ProductId]
                        FOREIGN KEY REFERENCES [dbo].[Product]([Id]) ON DELETE CASCADE,
        [Quantity]  INT NOT NULL
    );

    CREATE NONCLUSTERED INDEX [IX_Item_ProductId]
        ON [dbo].[Item] ([ProductId]);
END
GO

-- 3. AppUser Table (JWT Authentication & Role-Based Authorization)
IF OBJECT_ID(N'[dbo].[AppUser]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AppUser]
    (
        [Id]           INT            NOT NULL PRIMARY KEY IDENTITY(1,1),
        [Username]     NVARCHAR(100)  NOT NULL,
        [Email]        NVARCHAR(255)  NOT NULL,
        [PasswordHash] NVARCHAR(512)  NOT NULL,
        [Role]         NVARCHAR(50)   NOT NULL,
        [IsActive]     BIT            NOT NULL CONSTRAINT [DF_AppUser_IsActive] DEFAULT (1),
        [CreatedOn]    DATETIME       NOT NULL
    );

    CREATE UNIQUE NONCLUSTERED INDEX [UX_AppUser_Username]
        ON [dbo].[AppUser] ([Username]);

    CREATE UNIQUE NONCLUSTERED INDEX [UX_AppUser_Email]
        ON [dbo].[AppUser] ([Email]);
END
GO

-- 4. RefreshToken Table (Refresh Token Rotation & Revocation)
IF OBJECT_ID(N'[dbo].[RefreshToken]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RefreshToken]
    (
        [Id]              INT            NOT NULL PRIMARY KEY IDENTITY(1,1),
        [Token]           NVARCHAR(256)  NOT NULL,
        [ExpiresAt]       DATETIME       NOT NULL,
        [CreatedOn]       DATETIME       NOT NULL,
        [CreatedByIp]     NVARCHAR(64)   NULL,
        [RevokedAt]       DATETIME       NULL,
        [RevokedByIp]     NVARCHAR(64)   NULL,
        [ReplacedByToken] NVARCHAR(256)  NULL,
        [UserId]          INT            NOT NULL CONSTRAINT [FK_RefreshToken_AppUser_UserId]
                              FOREIGN KEY REFERENCES [dbo].[AppUser]([Id]) ON DELETE CASCADE
    );

    CREATE UNIQUE NONCLUSTERED INDEX [UX_RefreshToken_Token]
        ON [dbo].[RefreshToken] ([Token]);

    CREATE NONCLUSTERED INDEX [IX_RefreshToken_UserId]
        ON [dbo].[RefreshToken] ([UserId]);
END
GO
