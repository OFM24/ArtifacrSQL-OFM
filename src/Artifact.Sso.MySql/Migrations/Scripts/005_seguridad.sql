-- Sesiones abiertas, alertas, códigos de recuperación de MFA y claves compartidas entre instancias.
CREATE TABLE IF NOT EXISTS `sesiones` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Tipo` INT NOT NULL,
  `Cliente` VARCHAR(100) NULL,
  `DispositivoId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  `Ip` VARCHAR(45) NULL,
  `Red` VARCHAR(50) NULL,
  `UserAgent` VARCHAR(255) NULL,
  `Mfa` TINYINT(1) NOT NULL DEFAULT 0,
  `FechaCreado` DATETIME(6) NOT NULL,
  `UltimoUso` DATETIME(6) NOT NULL,
  `Expira` DATETIME(6) NOT NULL,
  `CerradaEn` DATETIME(6) NULL,
  PRIMARY KEY (`Guid`),
  KEY `IX_sesiones_Usuario` (`UsuarioGuid`, `Expira`),
  KEY `IX_sesiones_Expira` (`Expira`),
  CONSTRAINT `FK_sesiones_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- UsuarioGuid es nulo en las alertas que afectan a todo el sistema.
CREATE TABLE IF NOT EXISTS `alertas` (
  `Id` BIGINT NOT NULL AUTO_INCREMENT,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  `Tipo` INT NOT NULL,
  `Ip` VARCHAR(45) NULL,
  `Detalle` VARCHAR(500) NOT NULL,
  `Fecha` DATETIME(6) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_alertas_Usuario_Fecha` (`UsuarioGuid`, `Fecha`),
  CONSTRAINT `FK_alertas_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `codigos_recuperacion` (
  `Id` BIGINT NOT NULL AUTO_INCREMENT,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `CodigoHash` VARCHAR(64) NOT NULL,
  `UsadoEn` DATETIME(6) NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UX_codigos_recuperacion_Usuario_Codigo` (`UsuarioGuid`, `CodigoHash`),
  CONSTRAINT `FK_codigos_recuperacion_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Claves de ASP.NET Core Data Protection: permiten que todas las instancias lean las mismas cookies.
CREATE TABLE IF NOT EXISTS `DataProtectionKeys` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `FriendlyName` LONGTEXT NULL,
  `Xml` LONGTEXT NULL,
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
