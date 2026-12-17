-- ============================================================================
-- Product & Inventory RESTful API - MySQL 8.0 Initialization Script
-- Use this in MySQL Workbench if you switch DatabaseProvider to "MySql".
-- Note: EF Core Code-First (EnsureCreatedAsync) can also create these tables
-- automatically once the empty schema exists.
-- ============================================================================

CREATE DATABASE IF NOT EXISTS `product_inventory_db`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `product_inventory_db`;

-- 1. Product Table
CREATE TABLE IF NOT EXISTS `Product` (
    `Id`          INT           NOT NULL AUTO_INCREMENT,
    `ProductName` VARCHAR(255)  NOT NULL,
    `CreatedBy`   VARCHAR(100)  NOT NULL,
    `CreatedOn`   DATETIME(6)   NOT NULL,
    `ModifiedBy`  VARCHAR(100)  NULL,
    `ModifiedOn`  DATETIME(6)   NULL,
    PRIMARY KEY (`Id`),
    INDEX `IX_Product_ProductName` (`ProductName`),
    INDEX `IX_Product_CreatedOn` (`CreatedOn`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 2. Item Table
CREATE TABLE IF NOT EXISTS `Item` (
    `Id`        INT NOT NULL AUTO_INCREMENT,
    `ProductId` INT NOT NULL,
    `Quantity`  INT NOT NULL,
    PRIMARY KEY (`Id`),
    INDEX `IX_Item_ProductId` (`ProductId`),
    CONSTRAINT `FK_Item_Product_ProductId`
        FOREIGN KEY (`ProductId`) REFERENCES `Product` (`Id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 3. AppUser Table
CREATE TABLE IF NOT EXISTS `AppUser` (
    `Id`           INT           NOT NULL AUTO_INCREMENT,
    `Username`     VARCHAR(100)  NOT NULL,
    `Email`        VARCHAR(255)  NOT NULL,
    `PasswordHash` VARCHAR(512)  NOT NULL,
    `Role`         VARCHAR(50)   NOT NULL,
    `IsActive`     TINYINT(1)    NOT NULL DEFAULT 1,
    `CreatedOn`    DATETIME(6)   NOT NULL,
    PRIMARY KEY (`Id`),
    UNIQUE INDEX `UX_AppUser_Username` (`Username`),
    UNIQUE INDEX `UX_AppUser_Email` (`Email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 4. RefreshToken Table
CREATE TABLE IF NOT EXISTS `RefreshToken` (
    `Id`              INT           NOT NULL AUTO_INCREMENT,
    `Token`           VARCHAR(256)  NOT NULL,
    `ExpiresAt`       DATETIME(6)   NOT NULL,
    `CreatedOn`       DATETIME(6)   NOT NULL,
    `CreatedByIp`     VARCHAR(64)   NULL,
    `RevokedAt`       DATETIME(6)   NULL,
    `RevokedByIp`     VARCHAR(64)   NULL,
    `ReplacedByToken` VARCHAR(256)  NULL,
    `UserId`          INT           NOT NULL,
    PRIMARY KEY (`Id`),
    UNIQUE INDEX `UX_RefreshToken_Token` (`Token`),
    INDEX `IX_RefreshToken_UserId` (`UserId`),
    CONSTRAINT `FK_RefreshToken_AppUser_UserId`
        FOREIGN KEY (`UserId`) REFERENCES `AppUser` (`Id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
