-- Modelo CORE (2 de 2): GUID como clave de todo, y las tablas que dependen de ello. Quita las claves numéricas:
-- una versión anterior del SSO deja de funcionar con esta base de datos.
ALTER TABLE `usuarios`
  DROP FOREIGN KEY `FK_usuarios_objetos`,
  DROP FOREIGN KEY `FK_usuarios_roles`;
ALTER TABLE `usuarios`
  DROP KEY `UX_usuarios_ObjectId`,
  DROP KEY `IX_usuarios_RolId`,
  DROP COLUMN `ObjectId`,
  DROP COLUMN `RolId`,
  MODIFY COLUMN `ObjetoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  MODIFY COLUMN `RolGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  ADD UNIQUE KEY `UX_usuarios_Objeto` (`ObjetoGuid`),
  ADD KEY `IX_usuarios_Rol` (`RolGuid`);

DELETE FROM `roles` WHERE `Guid` IS NULL;
ALTER TABLE `roles`
  DROP PRIMARY KEY,
  DROP COLUMN `Id`,
  MODIFY COLUMN `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  MODIFY COLUMN `Codigo` VARCHAR(50) NOT NULL,
  ADD PRIMARY KEY (`Guid`),
  ADD UNIQUE KEY `UX_roles_Codigo` (`Codigo`);
INSERT INTO `roles` (`Guid`, `Codigo`, `Nombre`, `Descripcion`, `EsGlobal`) VALUES
  ('0b000000-0000-4000-8000-000000000002', 'AdminEmpresa', 'Administrador de empresa', 'Administra los usuarios y las filiales de su empresa', 0);

CREATE TABLE `roles_permisos` (
  `RolGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `PermisoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  PRIMARY KEY (`RolGuid`, `PermisoGuid`),
  KEY `IX_roles_permisos_Permiso` (`PermisoGuid`),
  CONSTRAINT `FK_roles_permisos_rol` FOREIGN KEY (`RolGuid`) REFERENCES `roles` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_roles_permisos_permiso` FOREIGN KEY (`PermisoGuid`) REFERENCES `permisos` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT INTO `roles_permisos` (`RolGuid`, `PermisoGuid`)
  SELECT r.`Guid`, p.`Guid` FROM `roles` r JOIN `permisos` p
  WHERE r.`Codigo` = 'Admin' OR (r.`Codigo` = 'AdminEmpresa' AND p.`Codigo` IN ('VerUsuarios', 'GestionarUsuarios', 'VerEmpresas', 'GestionarEmpresas'));

ALTER TABLE `objetos`
  DROP PRIMARY KEY,
  DROP KEY `UX_objetos_Guid`,
  DROP KEY `IX_objetos_Empresa_Sistema`,
  DROP COLUMN `Id`,
  DROP COLUMN `Tipo`,
  DROP COLUMN `Empresa`,
  MODIFY COLUMN `TipoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  MODIFY COLUMN `Nombre` VARCHAR(150) NOT NULL,
  ADD PRIMARY KEY (`Guid`),
  ADD KEY `IX_objetos_Tipo` (`TipoGuid`),
  ADD KEY `IX_objetos_Padre` (`PadreGuid`);
-- RESTRICT: no se borra un objeto con hijos.
ALTER TABLE `objetos`
  ADD CONSTRAINT `FK_objetos_tipo` FOREIGN KEY (`TipoGuid`) REFERENCES `tipos_objeto` (`Guid`) ON DELETE RESTRICT,
  ADD CONSTRAINT `FK_objetos_padre` FOREIGN KEY (`PadreGuid`) REFERENCES `objetos` (`Guid`) ON DELETE RESTRICT;
ALTER TABLE `usuarios`
  ADD CONSTRAINT `FK_usuarios_objeto` FOREIGN KEY (`ObjetoGuid`) REFERENCES `objetos` (`Guid`) ON DELETE RESTRICT,
  ADD CONSTRAINT `FK_usuarios_rol` FOREIGN KEY (`RolGuid`) REFERENCES `roles` (`Guid`) ON DELETE RESTRICT;
ALTER TABLE `empresas`
  ADD CONSTRAINT `FK_empresas_objeto` FOREIGN KEY (`ObjetoGuid`) REFERENCES `objetos` (`Guid`) ON DELETE RESTRICT;

-- Rol adicional de un usuario sobre otra rama.
CREATE TABLE `accesos` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ObjetoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `RolGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Desde` DATETIME(6) NOT NULL,
  `Hasta` DATETIME(6) NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_accesos_Usuario_Objeto_Rol` (`UsuarioGuid`, `ObjetoGuid`, `RolGuid`),
  KEY `IX_accesos_Objeto` (`ObjetoGuid`),
  KEY `IX_accesos_Rol` (`RolGuid`),
  CONSTRAINT `CK_accesos_vigencia` CHECK (`Hasta` > `Desde`),
  CONSTRAINT `FK_accesos_usuario` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_accesos_objeto` FOREIGN KEY (`ObjetoGuid`) REFERENCES `objetos` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_accesos_rol` FOREIGN KEY (`RolGuid`) REFERENCES `roles` (`Guid`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ClientId usa la intercalación de OpenIddictApplications.
CREATE TABLE `aplicaciones` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Nombre` VARCHAR(100) NOT NULL,
  `ClientId` VARCHAR(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NULL,
  `Enabled` TINYINT(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_aplicaciones_ClientId` (`ClientId`),
  CONSTRAINT `FK_aplicaciones_cliente` FOREIGN KEY (`ClientId`) REFERENCES `OpenIddictApplications` (`ClientId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT INTO `aplicaciones` (`Guid`, `Nombre`, `ClientId`)
  SELECT UUID(), LEFT(COALESCE(NULLIF(TRIM(`DisplayName`), ''), `ClientId`), 100), `ClientId` FROM `OpenIddictApplications` WHERE `ClientId` IS NOT NULL;

CREATE TABLE `empresas_aplicaciones` (
  `EmpresaGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `AplicacionGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Desde` DATETIME(6) NOT NULL,
  `Hasta` DATETIME(6) NULL,
  PRIMARY KEY (`EmpresaGuid`, `AplicacionGuid`),
  KEY `IX_empresas_aplicaciones_Aplicacion` (`AplicacionGuid`),
  CONSTRAINT `CK_empresas_aplicaciones_vigencia` CHECK (`Hasta` > `Desde`),
  CONSTRAINT `FK_empresas_aplicaciones_empresa` FOREIGN KEY (`EmpresaGuid`) REFERENCES `empresas` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_empresas_aplicaciones_aplicacion` FOREIGN KEY (`AplicacionGuid`) REFERENCES `aplicaciones` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
-- Hasta ahora cualquiera podía entrar en todas: así nadie pierde el acceso al actualizar.
INSERT INTO `empresas_aplicaciones` (`EmpresaGuid`, `AplicacionGuid`, `Desde`)
  SELECT e.`Guid`, a.`Guid`, UTC_TIMESTAMP(6) FROM `empresas` e JOIN `aplicaciones` a;

CREATE TABLE `proveedores_sso` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ObjetoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Issuer` VARCHAR(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NOT NULL,
  `ClientId` VARCHAR(255) NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_proveedores_sso_Objeto` (`ObjetoGuid`),
  UNIQUE KEY `UX_proveedores_sso_Issuer` (`Issuer`),
  CONSTRAINT `FK_proveedores_sso_objeto` FOREIGN KEY (`ObjetoGuid`) REFERENCES `objetos` (`Guid`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- El sub distingue mayúsculas: dos que solo difieran en eso son personas distintas.
CREATE TABLE `identidades_sso` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ObjetoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ProveedorGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Subject` VARCHAR(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NOT NULL,
  `FechaVinculo` DATETIME(6) NOT NULL,
  `UltimoUso` DATETIME(6) NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_identidades_sso_Proveedor_Subject` (`ProveedorGuid`, `Subject`),
  KEY `IX_identidades_sso_Objeto` (`ObjetoGuid`),
  CONSTRAINT `FK_identidades_sso_objeto` FOREIGN KEY (`ObjetoGuid`) REFERENCES `objetos` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_identidades_sso_proveedor` FOREIGN KEY (`ProveedorGuid`) REFERENCES `proveedores_sso` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Tokens de otros SSO: solo su hash. Los de este siguen en OpenIddictTokens y tokens_larga_duracion.
CREATE TABLE `tokens_sso` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `IdentidadGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Tipo` INT NOT NULL,
  `Hash` CHAR(64) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Emitido` DATETIME(6) NOT NULL,
  `Expira` DATETIME(6) NOT NULL,
  `RevocadoEn` DATETIME(6) NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_tokens_sso_Hash` (`Hash`),
  KEY `IX_tokens_sso_Identidad` (`IdentidadGuid`, `Expira`),
  CONSTRAINT `FK_tokens_sso_identidad` FOREIGN KEY (`IdentidadGuid`) REFERENCES `identidades_sso` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
