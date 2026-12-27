-- Modelo CORE (1 de 2): catálogos, columnas nuevas y copia de los datos. No quita nada: eso lo hace 010.
-- Haz una copia de seguridad antes: MySQL no deshace los ALTER si un script falla a medias.
CREATE TABLE `tipos_objeto` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Codigo` VARCHAR(50) NOT NULL,
  `Nombre` VARCHAR(100) NOT NULL,
  `PuedeSerRaiz` TINYINT(1) NOT NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_tipos_objeto_Codigo` (`Codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- De qué tipos puede colgar cada uno.
CREATE TABLE `tipos_objeto_padres` (
  `TipoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `PadreGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  PRIMARY KEY (`TipoGuid`, `PadreGuid`),
  KEY `IX_tipos_objeto_padres_Padre` (`PadreGuid`),
  CONSTRAINT `FK_tipos_objeto_padres_tipo` FOREIGN KEY (`TipoGuid`) REFERENCES `tipos_objeto` (`Guid`) ON DELETE CASCADE,
  CONSTRAINT `FK_tipos_objeto_padres_padre` FOREIGN KEY (`PadreGuid`) REFERENCES `tipos_objeto` (`Guid`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Los Guid coinciden con TiposObjeto (Sso.Domain).
INSERT INTO `tipos_objeto` (`Guid`, `Codigo`, `Nombre`, `PuedeSerRaiz`) VALUES
  ('0a000000-0000-4000-8000-000000000001', 'Empresa', 'Empresa', 1),
  ('0a000000-0000-4000-8000-000000000002', 'Unidad', 'Unidad', 0),
  ('0a000000-0000-4000-8000-000000000003', 'Usuario', 'Usuario', 1),
  ('0a000000-0000-4000-8000-000000000004', 'Recurso', 'Recurso', 0),
  ('0a000000-0000-4000-8000-000000000005', 'ProveedorSso', 'Proveedor de SSO', 1);

INSERT INTO `tipos_objeto_padres` (`TipoGuid`, `PadreGuid`) VALUES
  ('0a000000-0000-4000-8000-000000000001', '0a000000-0000-4000-8000-000000000001'),
  ('0a000000-0000-4000-8000-000000000002', '0a000000-0000-4000-8000-000000000001'),
  ('0a000000-0000-4000-8000-000000000002', '0a000000-0000-4000-8000-000000000002'),
  ('0a000000-0000-4000-8000-000000000003', '0a000000-0000-4000-8000-000000000001'),
  ('0a000000-0000-4000-8000-000000000003', '0a000000-0000-4000-8000-000000000002'),
  ('0a000000-0000-4000-8000-000000000004', '0a000000-0000-4000-8000-000000000001'),
  ('0a000000-0000-4000-8000-000000000004', '0a000000-0000-4000-8000-000000000002'),
  ('0a000000-0000-4000-8000-000000000004', '0a000000-0000-4000-8000-000000000004'),
  ('0a000000-0000-4000-8000-000000000005', '0a000000-0000-4000-8000-000000000001');

-- Codigo coincide con el enum Permiso.
CREATE TABLE `permisos` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Codigo` VARCHAR(50) NOT NULL,
  `Descripcion` VARCHAR(255) NOT NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_permisos_Codigo` (`Codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `permisos` (`Guid`, `Codigo`, `Descripcion`) VALUES
  ('0c000000-0000-4000-8000-000000000001', 'VerUsuarios', 'Ver los usuarios'),
  ('0c000000-0000-4000-8000-000000000002', 'GestionarUsuarios', 'Verificar, bloquear y asignar empresa, rol y accesos a los usuarios'),
  ('0c000000-0000-4000-8000-000000000003', 'VerEmpresas', 'Ver las empresas'),
  ('0c000000-0000-4000-8000-000000000004', 'GestionarEmpresas', 'Crear, cambiar, mover y deshabilitar empresas'),
  ('0c000000-0000-4000-8000-000000000005', 'GestionarAplicaciones', 'Registrar aplicaciones y asignarlas a empresas (solo en roles globales)'),
  ('0c000000-0000-4000-8000-000000000006', 'GestionarRoles', 'Asignar los roles de cada aplicación (solo en roles globales)'),
  ('0c000000-0000-4000-8000-000000000007', 'GestionarSso', 'Administrar los proveedores de SSO (solo en roles globales)'),
  ('0c000000-0000-4000-8000-000000000008', 'VerAuditoria', 'Consultar la auditoría (solo en roles globales)');

-- Codigo coincide con el enum CodigoRol.
ALTER TABLE `roles`
  ADD COLUMN `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL FIRST,
  ADD COLUMN `Codigo` VARCHAR(50) NULL AFTER `Guid`,
  ADD COLUMN `EsGlobal` TINYINT(1) NOT NULL DEFAULT 0;
UPDATE `roles` SET `Guid` = '0b000000-0000-4000-8000-000000000001', `Codigo` = 'Admin', `EsGlobal` = 1, `Descripcion` = 'Administra todo CORE' WHERE `Id` = 1;
UPDATE `roles` SET `Guid` = '0b000000-0000-4000-8000-000000000003', `Codigo` = 'Usuario', `Descripcion` = 'Entra en las aplicaciones de su empresa' WHERE `Id` = 2;

-- Una empresa por cada texto distinto de los usuarios verificados y de los demás objetos. El de quien no está verificado es solo lo que él dice.
CREATE TABLE `empresas` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `ObjetoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `RazonSocial` VARCHAR(150) NOT NULL,
  `IdentificadorFiscal` VARCHAR(20) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_empresas_Objeto` (`ObjetoGuid`),
  UNIQUE KEY `UX_empresas_IdentificadorFiscal` (`IdentificadorFiscal`),
  KEY `IX_empresas_RazonSocial` (`RazonSocial`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
INSERT INTO `empresas` (`Guid`, `ObjetoGuid`, `RazonSocial`)
  SELECT UUID(), UUID(), t.`Nombre` FROM (
    SELECT MIN(o.`Empresa`) AS `Nombre` FROM `objetos` o LEFT JOIN `usuarios` u ON u.`ObjectId` = o.`Id`
    WHERE u.`Guid` IS NULL OR u.`Verificado` = 1 GROUP BY o.`Empresa`) t;

ALTER TABLE `objetos`
  ADD COLUMN `TipoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL AFTER `Guid`,
  ADD COLUMN `PadreGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL AFTER `TipoGuid`,
  ADD COLUMN `Nombre` VARCHAR(150) NULL AFTER `PadreGuid`;
UPDATE `objetos` o LEFT JOIN `usuarios` u ON u.`ObjectId` = o.`Id` LEFT JOIN `empresas` e ON e.`RazonSocial` = o.`Empresa`
  SET o.`Nombre` = COALESCE(u.`NombreUsuario`, o.`Sistema`),
      o.`TipoGuid` = IF(u.`Guid` IS NULL, '0a000000-0000-4000-8000-000000000004', '0a000000-0000-4000-8000-000000000003'),
      o.`PadreGuid` = IF(u.`Guid` IS NULL OR u.`Verificado` = 1, e.`ObjetoGuid`, NULL);
INSERT INTO `objetos` (`Guid`, `TipoGuid`, `Nombre`, `Tipo`, `Empresa`, `Sistema`, `Enabled`, `Validated`, `FechaCreado`, `FechaModificado`)
  SELECT `ObjetoGuid`, '0a000000-0000-4000-8000-000000000001', `RazonSocial`, 0, `RazonSocial`, 'SSO', 1, 1, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6) FROM `empresas`;

ALTER TABLE `usuarios`
  ADD COLUMN `ObjetoGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL AFTER `Email`,
  ADD COLUMN `EmpresaSolicitada` VARCHAR(150) NULL AFTER `ObjetoGuid`,
  ADD COLUMN `RolGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL AFTER `EmpresaSolicitada`;
UPDATE `usuarios` u JOIN `objetos` o ON o.`Id` = u.`ObjectId`
  SET u.`ObjetoGuid` = o.`Guid`,
      u.`EmpresaSolicitada` = IF(u.`Verificado` = 1, NULL, o.`Empresa`),
      u.`RolGuid` = IF(u.`RolId` = 1, '0b000000-0000-4000-8000-000000000001', '0b000000-0000-4000-8000-000000000003');
