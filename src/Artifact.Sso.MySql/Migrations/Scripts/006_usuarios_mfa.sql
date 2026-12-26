-- Una sola sentencia: MySQL no deshace los ALTER si un script falla a medias.
ALTER TABLE `usuarios`
  ADD COLUMN `TotpSecreto` VARCHAR(512) NULL,
  ADD COLUMN `TotpActivadoEn` DATETIME(6) NULL,
  ADD COLUMN `TotpUltimoPaso` BIGINT NULL;
