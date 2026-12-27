# ArtifacrSQL-OFM

Dominio del SSO y su adaptador de MySQL 8. Los usa [SSO-OFM](https://github.com/OFM24/SSO-OFM).

| Proyecto | Contenido |
| --- | --- |
| `Sso.Domain` | Entidades, objetos de valor (`Email`, `NombreUsuario`), reglas e interfaces de repositorio. Sin dependencias |
| `Artifact.Sso.MySql` | Implementa esas interfaces con EF Core y contiene los scripts de las tablas |

El estado de una entidad solo cambia con sus métodos (`usuario.Bloquear()`, `usuario.Verificar()`...). Los contadores de fallos y el consumo de códigos son operaciones atómicas del repositorio: hacerlo en memoria permitiría saltarse los límites con peticiones simultáneas.

## Modelo

- **`objetos`**: `Id` (int) es la clave primaria y `Guid` una clave alternativa única y obligatoria. MySQL solo admite una clave primaria por tabla. `OwnerGuid` apunta al usuario propietario.
- **`usuarios`**: `Guid` es la clave primaria y `ObjectId` apunta a `objetos.Id`; cada usuario tiene su propio objeto.
- **`sesiones`**, **`alertas`** y **`codigos_recuperacion`**: accesos abiertos, avisos de seguridad y segundo factor (el secreto TOTP va cifrado en `usuarios`).
- **`tokens_larga_duracion`**: tokens opacos de hasta 2 años; solo se guarda su hash.
- **`DataProtectionKeys`**: claves de cookies compartidas entre instancias.
- **`auditoria`** y **`auditoria_cadena`**: eventos que no se pueden modificar (triggers) y que van sellados en cadena. `auditoria_login` es la tabla anterior: conserva su historial, pero ya no se usa.
- **`roles`**, **`roles_aplicacion`** y **`usuarios_roles_aplicacion`**: rol global y roles propios de cada aplicación.
- **`passkeys`** y **`sesiones_clientes`**: claves públicas WebAuthn, y aplicaciones a las que avisar al cerrar cada sesión.
- **`historico_passwords`**.
- **`OpenIddict*`**: tablas del servidor OpenID Connect.

La contraseña se guarda como hash Argon2id con sal y el API secret como SHA-256; ninguno se puede recuperar. Todas las fechas son UTC.

## Uso

```csharp
builder.Services.AddSsoMySql(builder.Configuration); // lee ConnectionStrings:SsoConnection
app.Services.GetRequiredService<DataBaseInitializer>().Aplicar(); // crea la BD y aplica los scripts pendientes
```

Los scripts están en `src/Artifact.Sso.MySql/Migrations/Scripts` y también se pueden ejecutar a mano, en orden. DbUp apunta los aplicados en `schemaversions`: no modifiques uno ya aplicado, añade otro con el número siguiente.

`Aplicar` crea también los triggers de `auditoria`. Si el usuario de MySQL no puede crearlos, continúa sin ellos; `AuditoriaProtegidaAsync` lo indica.

`EnExclusivaAsync` evita que varias instancias inicialicen la base de datos a la vez.

## Tests

`dotnet test` usa Docker. Para usar otro servidor, define `SSO_TEST_MYSQL` con una cadena de conexión sin base de datos; cada clase de tests crea la suya y la borra al terminar.
