-- Tokens opacos de larga duración. Solo se guarda su hash: quien lea la tabla no puede usarlos.
CREATE TABLE IF NOT EXISTS `tokens_larga_duracion` (
  `Guid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `UsuarioGuid` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `Nombre` VARCHAR(100) NOT NULL,
  `Api` VARCHAR(100) NOT NULL,
  `Hash` CHAR(64) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
  `FechaCreado` DATETIME(6) NOT NULL,
  `Expira` DATETIME(6) NOT NULL,
  `UltimoUso` DATETIME(6) NULL,
  `RevocadoEn` DATETIME(6) NULL,
  PRIMARY KEY (`Guid`),
  UNIQUE KEY `UX_tokens_larga_duracion_Hash` (`Hash`),
  KEY `IX_tokens_larga_duracion_Usuario` (`UsuarioGuid`, `Expira`),
  KEY `IX_tokens_larga_duracion_Expira` (`Expira`),
  CONSTRAINT `FK_tokens_larga_duracion_usuarios` FOREIGN KEY (`UsuarioGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
