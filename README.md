# ArtifacrSQL-OFM

Dominio del SSO y su adaptador de MySQL 8. Los usa [SSO-OFM](https://github.com/OFM24/SSO-OFM).

| Proyecto | Contenido |
| --- | --- |
| `Sso.Domain` | Entidades, objetos de valor (`Email`, `NombreUsuario`), reglas e interfaces de repositorio. Sin dependencias |
| `Artifact.Sso.MySql` | Implementa esas interfaces con EF Core y contiene los scripts de las tablas |

El estado de una entidad solo cambia con sus métodos (`usuario.Bloquear()`, `usuario.Verificar()`...). Los contadores de fallos y el consumo de códigos son operaciones atómicas del repositorio: hacerlo en memoria permitiría saltarse los límites con peticiones simultáneas.

## Modelo

Todo se identifica y se relaciona con GUID (versión 7, ordenado por fecha). Las entidades están en `Sso.Domain`, carpeta `Organizacion`.

- **`objetos`** y **`tipos_objeto`**: árbol de empresas, unidades, usuarios, recursos y SSO. Cada objeto tiene un padre como máximo, y su tipo decide de cuáles puede colgar. Deshabilitar uno deja sin efecto toda su rama. `OwnerGuid` apunta al usuario responsable.
- **`empresas`**: con filiales a cualquier nivel.
- **`usuarios`**: cada uno tiene su propio objeto, que cuelga de su empresa, y un rol. `EmpresaSolicitada` es lo que escribió al registrarse y no da acceso a nada.
- **`roles`**, **`permisos`** y **`roles_permisos`**: coinciden con los enums `CodigoRol` y `Permiso`. Añadir uno exige un script y una versión nueva; cambiar los permisos de un rol, solo la tabla.
- **`accesos`**: rol adicional de un usuario sobre otra rama, con fechas.
- **`aplicaciones`** y **`empresas_aplicaciones`**: qué empresas pueden usar cada aplicación. Las filiales no heredan las de su matriz.
- **`proveedores_sso`**, **`identidades_sso`** y **`tokens_sso`**: otros SSO, quién es cada objeto en ellos y sus tokens, de los que solo se guarda el hash.
- **`sesiones`**, **`alertas`** y **`codigos_recuperacion`**: accesos abiertos, avisos de seguridad y segundo factor (el secreto TOTP va cifrado en `usuarios`).
- **`tokens_larga_duracion`**: tokens opacos de hasta 2 años; solo se guarda su hash.
- **`DataProtectionKeys`**: claves de cookies compartidas entre instancias.
- **`auditoria`** y **`auditoria_cadena`**: eventos que no se pueden modificar (triggers) y que van sellados en cadena. `auditoria_login` es la tabla anterior: conserva su historial, pero ya no se usa.
- **`roles_aplicacion`** y **`usuarios_roles_aplicacion`**: roles propios de cada aplicación.
- **`passkeys`** y **`sesiones_clientes`**: claves públicas WebAuthn, y aplicaciones a las que avisar al cerrar cada sesión.
- **`historico_passwords`**.
- **`OpenIddict*`**: tablas del servidor OpenID Connect.

La contraseña se guarda como hash Argon2id con sal y el API secret como SHA-256; ninguno se puede recuperar. Todas las fechas son UTC.

### Extenderlo

Para añadir, por ejemplo, contratos: registra el tipo en `tipos_objeto` y `tipos_objeto_padres`, y crea la clase y su tabla con un `ObjetoGuid`. Heredan el árbol, los permisos y el estado.

### Actualizar una base anterior

Los scripts `009` y `010` convierten los datos. **Haz antes una copia:** el `010` borra las claves numéricas y la versión anterior del SSO deja de funcionar.

- Crean una empresa por cada texto distinto de los usuarios verificados. "Acme" y "Acme SL" quedan separadas: únelas moviendo a sus usuarios.
- Le asignan todas las aplicaciones existentes, para que nadie pierda el acceso.

## Uso

```csharp
builder.Services.AddSsoMySql(builder.Configuration); // lee ConnectionStrings:SsoConnection
app.Services.GetRequiredService<DataBaseInitializer>().Aplicar(); // crea la BD y aplica los scripts pendientes
```

Los scripts están en `src/Artifact.Sso.MySql/Migrations/Scripts` y también se pueden ejecutar a mano, en orden. DbUp apunta los aplicados en `schemaversions`: no modifiques uno ya aplicado, añade otro con el número siguiente.

`Aplicar` crea también los triggers de `auditoria`. Si el usuario de MySQL no puede crearlos, continúa sin ellos; `AuditoriaProtegidaAsync` lo indica.

`EnExclusivaAsync` evita que varias instancias inicialicen la base de datos a la vez.

## Formato

CSharpier, a 140 columnas: `dotnet tool restore` y `dotnet csharpier format src tests` (`check` para comprobarlo).

## Tests

`dotnet test` usa Docker. Para usar otro servidor, define `SSO_TEST_MYSQL` con una cadena de conexión sin base de datos; cada clase de tests crea la suya y la borra al terminar.
