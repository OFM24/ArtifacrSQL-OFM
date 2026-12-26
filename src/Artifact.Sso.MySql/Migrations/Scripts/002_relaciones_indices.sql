-- objetos y usuarios se referencian mutuamente: esta FK solo puede crearse cuando existen ambas tablas.
ALTER TABLE `objetos`
  ADD KEY `IX_objetos_OwnerGuid` (`OwnerGuid`),
  ADD CONSTRAINT `FK_objetos_owner` FOREIGN KEY (`OwnerGuid`) REFERENCES `usuarios` (`Guid`) ON DELETE SET NULL;
