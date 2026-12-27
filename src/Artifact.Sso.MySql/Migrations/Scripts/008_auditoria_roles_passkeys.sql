-- Registro de auditoría. Sustituye a auditoria_login, que se conserva solo como histórico.
-- Sin claves ajenas: borrar un usuario no debe modificar lo que hizo. Cada fila lleva un sello que depende de la anterior.
CREATE TABLE IF NOT EXISTS `auditoria` (
  `Id` BIGINT NOT NULL,
  `Fecha` DATETIME(6) NOT NULL,
  `Tipo` INT NOT NULL,
  `Resultado` INT NULL,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  `ActorGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  `Ip` VARCHAR(45) NULL,
  `Dispositivo` VARCHAR(255) NULL,
  `Detalle` VARCHAR(500) NULL,
  `Sello` CHAR(64) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_auditoria_Usuario` (`UsuarioGuid`, `Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Una sola fila: último eslabón y clave del sello, cifrada por la aplicación.
CREATE TABLE IF NOT EXISTS `auditoria_cadena` (
  `Id` INT NOT NULL,
  `Ultimo` BIGINT NOT NULL,
  `Sello` CHAR(64) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Clave` VARCHAR(1024) NULL,
  PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT IGNORE INTO `auditoria_cadena` (`Id`, `Ultimo`, `Sello`) VALUES (1, 0, REPEAT('0', 64));

-- Roles que solo tienen sentido en una aplicación. ClienteId usa la intercalación de OpenIddictApplications.
CREATE TABLE IF NOT EXISTS `roles_aplicacion` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ClienteId` VARCHAR(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NOT NULL,
  `Nombre` VARCHAR(50) NOT NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_roles_aplicacion_Cliente_Nombre` (`ClienteId`, `Nombre`),
  CONSTRAINT `FK_roles_aplicacion_cliente` FOREIGN KEY (`ClienteId`) REFERENCES `OpenIddictApplications` (`ClientId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `usuarios_roles_aplicacion` (
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `RolGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  PRIMARY KEY (`UsuarioGuid`, `RolGuid`),
  KEY `IX_usuarios_roles_aplicacion_Rol` (`RolGuid`),
  CONSTRAINT `FK_usuarios_roles_aplicacion_usuario` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_usuarios_roles_aplicacion_rol` FOREIGN KEY (`RolGuid`) REFERENCES `roles_aplicacion` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Aplicaciones que han usado cada sesión y hay que avisar cuando se cierre (OpenID Connect Back-Channel Logout).
CREATE TABLE IF NOT EXISTS `sesiones_clientes` (
  `SesionGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ClienteId` VARCHAR(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NOT NULL,
  `Intentos` INT NOT NULL DEFAULT 0,
  `ProximoIntento` DATETIME(6) NULL,
  `AvisadoEn` DATETIME(6) NULL,
  PRIMARY KEY (`SesionGuid`, `ClienteId`),
  KEY `IX_sesiones_clientes_Pendientes` (`AvisadoEn`, `ProximoIntento`),
  CONSTRAINT `FK_sesiones_clientes_sesion` FOREIGN KEY (`SesionGuid`) REFERENCES `sesiones` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_sesiones_clientes_cliente` FOREIGN KEY (`ClienteId`) REFERENCES `OpenIddictApplications` (`ClientId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Solo la clave pública: la privada no sale del dispositivo del usuario.
CREATE TABLE IF NOT EXISTS `passkeys` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Nombre` VARCHAR(100) NOT NULL,
  `CredencialId` VARBINARY(1023) NOT NULL,
  `ClavePublica` VARBINARY(2048) NOT NULL,
  `Contador` BIGINT NOT NULL,
  `FechaCreado` DATETIME(6) NOT NULL,
  `UltimoUso` DATETIME(6) NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_passkeys_Credencial` (`CredencialId`),
  KEY `IX_passkeys_Usuario` (`UsuarioGuid`),
  CONSTRAINT `FK_passkeys_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
