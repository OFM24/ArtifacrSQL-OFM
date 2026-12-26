-- Los Id coinciden con las constantes de Entities/Rol.cs.
INSERT INTO `roles` (`Id`, `Nombre`, `Descripcion`) VALUES
  (1, 'Admin', 'Administra usuarios y objetos del SSO'),
  (2, 'Usuario', 'Accede a las aplicaciones conectadas al SSO')
ON DUPLICATE KEY UPDATE `Nombre` = VALUES(`Nombre`), `Descripcion` = VALUES(`Descripcion`);
