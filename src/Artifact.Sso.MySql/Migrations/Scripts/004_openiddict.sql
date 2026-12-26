-- Tablas de OpenIddict 7. Los nombres y tipos deben coincidir con su modelo de EF Core.
-- Los Id son ascii para que los índices compuestos no superen los 3072 bytes de InnoDB.
CREATE TABLE IF NOT EXISTS `OpenIddictApplications` (
  `Id` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `ApplicationType` VARCHAR(50) NULL,
  `ClientId` VARCHAR(100) NULL,
  `ClientSecret` LONGTEXT NULL,
  `ClientType` VARCHAR(50) NULL,
  `ConcurrencyToken` VARCHAR(50) NULL,
  `ConsentType` VARCHAR(50) NULL,
  `DisplayName` LONGTEXT NULL,
  `DisplayNames` LONGTEXT NULL,
  `JsonWebKeySet` LONGTEXT NULL,
  `Permissions` LONGTEXT NULL,
  `PostLogoutRedirectUris` LONGTEXT NULL,
  `Properties` LONGTEXT NULL,
  `RedirectUris` LONGTEXT NULL,
  `Requirements` LONGTEXT NULL,
  `Settings` LONGTEXT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_OpenIddictApplications_ClientId` (`ClientId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_bin;

CREATE TABLE IF NOT EXISTS `OpenIddictScopes` (
  `Id` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `ConcurrencyToken` VARCHAR(50) NULL,
  `Description` LONGTEXT NULL,
  `Descriptions` LONGTEXT NULL,
  `DisplayName` LONGTEXT NULL,
  `DisplayNames` LONGTEXT NULL,
  `Name` VARCHAR(200) NULL,
  `Properties` LONGTEXT NULL,
  `Resources` LONGTEXT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_OpenIddictScopes_Name` (`Name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_bin;

CREATE TABLE IF NOT EXISTS `OpenIddictAuthorizations` (
  `Id` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `ApplicationId` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NULL,
  `ConcurrencyToken` VARCHAR(50) NULL,
  `CreationDate` DATETIME(6) NULL,
  `Properties` LONGTEXT NULL,
  `Scopes` LONGTEXT NULL,
  `Status` VARCHAR(50) NULL,
  `Subject` VARCHAR(400) NULL,
  `Type` VARCHAR(50) NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_OpenIddictAuthorizations_ApplicationId_Status_Subject_Type` (`ApplicationId`, `Status`, `Subject`, `Type`),
  CONSTRAINT `FK_OpenIddictAuthorizations_Applications` FOREIGN KEY (`ApplicationId`) REFERENCES `OpenIddictApplications` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_bin;

CREATE TABLE IF NOT EXISTS `OpenIddictTokens` (
  `Id` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
  `ApplicationId` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NULL,
  `AuthorizationId` VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NULL,
  `ConcurrencyToken` VARCHAR(50) NULL,
  `CreationDate` DATETIME(6) NULL,
  `ExpirationDate` DATETIME(6) NULL,
  `Payload` LONGTEXT NULL,
  `Properties` LONGTEXT NULL,
  `RedemptionDate` DATETIME(6) NULL,
  `ReferenceId` VARCHAR(100) NULL,
  `Status` VARCHAR(50) NULL,
  `Subject` VARCHAR(400) NULL,
  `Type` VARCHAR(150) NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_OpenIddictTokens_ApplicationId_Status_Subject_Type` (`ApplicationId`, `Status`, `Subject`, `Type`),
  KEY `IX_OpenIddictTokens_AuthorizationId` (`AuthorizationId`),
  UNIQUE KEY `IX_OpenIddictTokens_ReferenceId` (`ReferenceId`),
  CONSTRAINT `FK_OpenIddictTokens_Applications` FOREIGN KEY (`ApplicationId`) REFERENCES `OpenIddictApplications` (`Id`),
  CONSTRAINT `FK_OpenIddictTokens_Authorizations` FOREIGN KEY (`AuthorizationId`) REFERENCES `OpenIddictAuthorizations` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_bin;
