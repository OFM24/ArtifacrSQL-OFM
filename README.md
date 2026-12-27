# ArtifacrSQL-OFM

Librería `Artifact.Sso.MySql`: modelo de dominio del SSO, acceso a MySQL 8 con EF Core y scripts para crear las tablas. La usa [SSO-OFM](https://github.com/OFM24/SSO-OFM).

## Modelo

- **`objetos`**: `Id` (int) es la clave primaria y `Guid` una clave alternativa única y obligatoria. MySQL solo admite una clave primaria por tabla. `OwnerGuid` apunta al usuario propietario.
- **`usuarios`**: `Guid` es la clave primaria y `ObjectId` apunta a `objetos.Id`; cada usuario tiene su propio objeto.
- **`sesiones`**, **`alertas`** y **`codigos_recuperacion`**: accesos abiertos, avisos de seguridad y segundo factor (el secreto TOTP va cifrado en `usuarios`).
- **`DataProtectionKeys`**: claves de cookies compartidas entre instancias.
- **`roles`**, **`historico_passwords`** y **`auditoria_login`**.
- **`OpenIddict*`**: tablas del servidor OpenID Connect.

La contraseña se guarda como hash PBKDF2 con sal y el API secret como SHA-256; ninguno se puede recuperar. Todas las fechas son UTC.

## Uso

```csharp
builder.Services.AddSsoMySql(builder.Configuration); // lee ConnectionStrings:SsoConnection
app.Services.GetRequiredService<DataBaseInitializer>().Aplicar(); // crea la BD y aplica los scripts pendientes
```

Los scripts están en `src/Artifact.Sso.MySql/Migrations/Scripts` y también se pueden ejecutar a mano, en orden. DbUp apunta los aplicados en `schemaversions`: no modifiques uno ya aplicado, añade otro con el número siguiente.

`EnExclusivaAsync` evita que varias instancias inicialicen la base de datos a la vez.

## Tests

`dotnet test` usa Docker. Para usar otro servidor, define `SSO_TEST_MYSQL` con una cadena de conexión sin base de datos; cada clase de tests crea la suya y la borra al terminar.
