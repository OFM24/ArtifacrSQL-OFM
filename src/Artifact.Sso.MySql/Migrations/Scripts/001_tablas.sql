-- Tablas del dominio. Todas las fechas se guardan en UTC.
CREATE TABLE IF NOT EXISTS `roles` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `Nombre` VARCHAR(50) NOT NULL,
  `Descripcion` VARCHAR(255) NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_roles_Nombre` (`Nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Id es la clave primaria; Guid es clave alternativa (única y obligatoria).
CREATE TABLE IF NOT EXISTS `objetos` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Tipo` INT NOT NULL,
  `Empresa` VARCHAR(150) NOT NULL,
  `Sistema` VARCHAR(100) NOT NULL,
  `Enabled` TINYINT(1) NOT NULL DEFAULT 1,
  `Validated` TINYINT(1) NOT NULL DEFAULT 0,
  `FechaCreado` DATETIME(6) NOT NULL,
  `FechaModificado` DATETIME(6) NOT NULL,
  `OwnerGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_objetos_Guid` (`Guid`),
  KEY `IX_objetos_Empresa_Sistema` (`Empresa`, `Sistema`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `usuarios` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `NombreUsuario` VARCHAR(64) NOT NULL,
  `Email` VARCHAR(254) NOT NULL,
  `PasswordHash` VARCHAR(255) NOT NULL,
  `PasswordInicio` DATETIME(6) NOT NULL,
  `PasswordFin` DATETIME(6) NOT NULL,
  `ApiSecretHash` VARCHAR(64) NULL,
  `ApiSecretExpira` DATETIME(6) NULL,
  `ObjectId` INT NOT NULL,
  `RolId` INT NOT NULL,
  `LastLogin` DATETIME(6) NULL,
  `Blocked` TINYINT(1) NOT NULL DEFAULT 0,
  `Verificado` TINYINT(1) NOT NULL DEFAULT 0,
  `IntentosFallidos` INT NOT NULL DEFAULT 0,
  `BloqueadoHasta` DATETIME(6) NULL,
  `SecurityStamp` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `FechaCreado` DATETIME(6) NOT NULL,
  `FechaModificado` DATETIME(6) NOT NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_usuarios_NombreUsuario` (`NombreUsuario`),
  UNIQUE KEY `UX_usuarios_Email` (`Email`),
  UNIQUE KEY `UX_usuarios_ApiSecretHash` (`ApiSecretHash`),
  UNIQUE KEY `UX_usuarios_ObjectId` (`ObjectId`),
  KEY `IX_usuarios_RolId` (`RolId`),
  CONSTRAINT `CK_usuarios_vigencia` CHECK (`PasswordFin` > `PasswordInicio`),
  CONSTRAINT `FK_usuarios_objetos` FOREIGN KEY (`ObjectId`) REFERENCES `objetos` (`Id`) ON DELETE RESTRICT,
  CONSTRAINT `FK_usuarios_roles` FOREIGN KEY (`RolId`) REFERENCES `roles` (`Id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `historico_passwords` (
  `Id` BIGINT NOT NULL AUTO_INCREMENT,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `PasswordHash` VARCHAR(255) NOT NULL,
  `FechaCreado` DATETIME(6) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_historico_passwords_Usuario` (`UsuarioGuid`, `Id`),
  CONSTRAINT `FK_historico_passwords_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `auditoria_login` (
  `Id` BIGINT NOT NULL AUTO_INCREMENT,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  `Resultado` INT NOT NULL,
  `Ip` VARCHAR(45) NULL,
  `Fecha` DATETIME(6) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_auditoria_login_Usuario_Fecha` (`UsuarioGuid`, `Fecha`),
  KEY `IX_auditoria_login_Fecha` (`Fecha`),
  CONSTRAINT `FK_auditoria_login_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
