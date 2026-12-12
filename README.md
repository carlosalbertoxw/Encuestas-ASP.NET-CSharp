# Encuestas

Aplicación web de encuestas escrita en C# con ASP.NET Core MVC (.NET 10) y MySQL. Cada usuario registrado puede crear encuestas, ordenarlas en su tablero, compartir su perfil público y recibir respuestas de otros usuarios (calificación de 1 a 5 estrellas más comentario).

## Características

- Registro con **verificación de correo** (con página para pedir un enlace nuevo si se perdió o caducó) e inicio de sesión con autenticación por cookies (claims de ASP.NET Core).
- **Sesiones en el servidor** (tabla `a_sessions` vía `ITicketStore`): la cookie solo lleva un identificador, así que cerrar sesión o borrar la cuenta invalida la sesión aunque alguien haya copiado la cookie.
- **Restablecimiento de contraseña** por enlace con token firmado y caducidad (Data Protection, con claves persistidas en un volumen).
- **Cambio de correo con confirmación**: el correo nuevo queda pendiente y solo se aplica al abrir el enlace enviado a esa dirección; se avisa al correo anterior y se cierran todas las sesiones.
- Enlaces de los correos construidos con la URL pública configurada (`App:BaseUrl`), nunca con la cabecera `Host` de la petición.
- Correos con **bandeja de salida** (tabla `a_outbox`): las peticiones solo encolan y un proceso en segundo plano los envía por **SMTP** (MailKit) con reintentos y espera exponencial, así que una caída del servidor de correo no rompe el registro ni la recuperación. En local, **Mailpit** captura los correos y los muestra en una interfaz web.
- Contraseñas de 8 caracteres como mínimo, con hash PBKDF2-HMAC-SHA512 de ASP.NET Core Identity (210 000 iteraciones) y re-hash transparente cuando el hash guardado usa parámetros más débiles. El login hace el mismo trabajo exista o no la cuenta, para no revelar correos por el tiempo de respuesta.
- Sello de seguridad (*security stamp*): al cambiar la contraseña o el correo se invalidan las demás sesiones.
- Gestión de cuenta: editar nombre, cambiar usuario, correo y contraseña, y eliminar la cuenta (con borrado en cascada de sus datos).
- CRUD de encuestas con posición configurable; tablero, perfil público y respuestas **paginados**.
- Perfil público por nombre de usuario (`/User/Index?profile=usuario`), visible sin iniciar sesión. Para responder hay que entrar, y después del acceso se vuelve a la encuesta del enlace.
- Respuestas: calificación de 1 a 5 estrellas y comentario, **una por usuario y encuesta**. El dueño ve además un resumen con la media y el número de respuestas por calificación.
- Protección CSRF (antiforgery) en todos los POST y validación en servidor (ViewModels + DataAnnotations, con mensajes en español) y en cliente (sin jQuery).
- Límite de peticiones por IP en login/registro/recuperación y por usuario en el cambio de correo, más **bloqueo por cuenta** tras varias contraseñas incorrectas (al entrar o al confirmar cambios en la cuenta); los contadores viven en MySQL (`a_attempt_counters`), compartidos entre réplicas. Cabeceras de seguridad (CSP sin `unsafe-inline` en scripts) y logs sin correos ni enlaces con tokens.
- Logs en **JSON** fuera de desarrollo, con `TraceId`/`RequestId` por petición y cabecera `X-Request-Id` en cada respuesta.
- Acceso a datos con **Dapper** sobre MySqlConnector; migraciones con DbUp aplicadas al arrancar.
- Sondas `/health/live` (proceso) y `/health/ready` (incluye la base de datos), con `HEALTHCHECK` en la imagen.
- Imagen Docker *chiseled* (sin shell, usuario no root) y analizadores de .NET (`latest-recommended`) en cada compilación.

## Requisitos

- [SDK de .NET 10](https://dotnet.microsoft.com/download) (`global.json` fija la línea 10.0).
- [Docker](https://www.docker.com/) con Docker Compose, para MySQL 8.4 y Mailpit.

## Instalación y ejecución

### Opción A — Todo en Docker

Construye y levanta la aplicación (puerto 8080), MySQL y Mailpit:

```bash
docker compose up --build
```

La app arranca en `http://localhost:8080` en modo Producción (sin datos de demostración). Regístrate para crear una cuenta y abre los correos (confirmación, restablecimiento, cambio de correo) en Mailpit: `http://localhost:8025`.

### Opción B — Base de datos y Mailpit en Docker + app local (desarrollo)

```bash
# 1. Levantar MySQL y Mailpit
docker compose up -d db mailpit

# 2. Ejecutar la aplicación (aplica migraciones y, en Development, inserta datos demo)
dotnet run --project src/Encuestas.Web --launch-profile http
```

En Development los correos van a Mailpit (`localhost:1025`, configurado en `appsettings.Development.json`); la app no arranca sin SMTP y nunca escribe los correos en el log, porque llevan enlaces con tokens.

### Usuarios de demostración

En el entorno **Development** (Opción B), si la base está vacía se insertan dos cuentas de prueba **ya confirmadas**:

| Correo               | Contraseña | Nota                                            |
|----------------------|------------|-------------------------------------------------|
| `demo@encuestas.dev` | `demo1234` | Tiene una encuesta de ejemplo con una respuesta |
| `ana@encuestas.dev`  | `ana12345` | Responde la encuesta de la cuenta demo          |

## Configuración

| Clave (variable de entorno)                        | Descripción                                                         | Desarrollo |
|----------------------------------------------------|---------------------------------------------------------------------|------------|
| `ConnectionStrings:Default` (`ConnectionStrings__Default`) | Cadena de conexión de MySQL                                  | `appsettings.Development.json` |
| `App:BaseUrl` (`App__BaseUrl`)                     | URL pública; base de los enlaces de los correos. **Obligatoria**    | `http://localhost:5090` |
| `Smtp:Host`, `Smtp:Port` (`Smtp__Host`…)           | Servidor SMTP. **Obligatorio**                                      | Mailpit en `appsettings.Development.json` |
| `Smtp:UseStartTls`, `Smtp:User`, `Smtp:Password`, `Smtp:From` | STARTTLS (por defecto `true`), credenciales y remitente  | — |
| `DataProtection:KeysPath` (`DataProtection__KeysPath`) | Directorio donde se guardan las claves de Data Protection      | perfil del usuario |
| `RateLimiting:AuthPermitLimit`, `RateLimiting:AuthWindow` | Peticiones por IP permitidas en los formularios de acceso y su ventana | `10` por `00:01:00` |
| `RateLimiting:EmailChangePermitLimit`, `RateLimiting:EmailChangeWindow` | Solicitudes de cambio de correo por usuario y su ventana | `3` por `01:00:00` |

Para no versionar secretos locales, usa *user-secrets* de .NET:

```bash
dotnet user-secrets --project src/Encuestas.Web set "ConnectionStrings:Default" "Server=...;Password=...;"
```

Docker Compose se personaliza copiando `.env.example` a `.env`:

| Variable              | Descripción                                   | Por defecto             |
|-----------------------|-----------------------------------------------|-------------------------|
| `MYSQL_ROOT_PASSWORD` | Contraseña de root de MySQL                   | `root`                  |
| `MYSQL_DATABASE`      | Nombre de la base de datos                    | `encuestas`             |
| `MYSQL_USER`          | Usuario de la aplicación                      | `encuestas`             |
| `MYSQL_PASSWORD`      | Contraseña del usuario                        | `encuestas`             |
| `MYSQL_PORT`          | Puerto de MySQL en el host (solo `127.0.0.1`) | `3306`                  |
| `WEB_PORT`            | Puerto de la aplicación web (Opción A)        | `8080`                  |
| `APP_BASE_URL`        | URL pública (cámbiala si cambias `WEB_PORT`)  | `http://localhost:8080` |
| `MAILPIT_SMTP_PORT`   | Puerto SMTP de Mailpit (solo `127.0.0.1`)     | `1025`                  |
| `MAILPIT_UI_PORT`     | Interfaz web de Mailpit (solo `127.0.0.1`)    | `8025`                  |

Los valores por defecto son solo para desarrollo local.

Tras un *reverse proxy*, agrega su red a `KnownIPNetworks` (o `KnownProxies`) en `AddHosting`, dentro de [ServiceRegistration.cs](src/Encuestas.Web/Infrastructure/ServiceRegistration.cs), para que se respeten `X-Forwarded-For`/`X-Forwarded-Proto`.

## Estructura del proyecto

```
src/
  Encuestas.Web/      # ASP.NET Core MVC: controladores, vistas Razor, wwwroot (Bootstrap 5.3, sin jQuery)
    Controllers/      # User (inicio, acceso, recuperación), Account (gestión de la cuenta), Poll, Answer, Error
    Models/           # ViewModels con validación DataAnnotations
    Services/         # AccountService (flujos de la cuenta), AuthService, PasswordService, TokenService, AccountLockout...
    Infrastructure/   # Registro de servicios, EmailOutbox + OutboxDispatcher, RateLimitAttribute, MySqlTicketStore,
                      # MySqlAttemptCounterStore, DatabaseCleanupService, MigrationRunner (DbUp), DevDataSeeder
    Migrations/       # Scripts SQL versionados, embebidos en el ensamblado
  Encuestas.Data/     # Repositorios con Dapper sobre MySqlConnector (RepositoryResult, PagedResult, AnswerSummary)
  Encuestas.Model/    # Entidades: User, UserProfile, Poll, Answer
tests/
  Encuestas.Tests/    # xUnit v3: unitarias + integración (trait Category=Integration, Testcontainers y WebApplicationFactory)
docs/decisiones.md    # Decisiones de diseño y alternativas descartadas
Dockerfile            # Imagen multi-stage (runtime chiseled, usuario no root, HEALTHCHECK)
docker-compose.yml    # web + MySQL 8.4 + Mailpit, con volúmenes para datos y claves
global.json           # Versión del SDK y runner de pruebas (Microsoft.Testing.Platform)
```

## Pruebas

Las pruebas usan xUnit v3 sobre Microsoft.Testing.Platform (activado en `global.json`):

```bash
# Suite completa (las de integración requieren Docker en ejecución)
dotnet test --solution Encuestas.slnx

# Solo unitarias (rápidas, sin Docker)
dotnet test --solution Encuestas.slnx --filter-not-trait "Category=Integration"

# Solo integración (Testcontainers)
dotnet test --solution Encuestas.slnx --filter-trait "Category=Integration"
```

- **Unitarias**: hashing y re-hash (`PasswordService`), flujo de inicio de sesión (`AuthService`), tokens firmados de confirmación, cambio de correo y restablecimiento (`TokenService`), bloqueo por cuenta (con un almacén de contadores en memoria), caché del sello, paginación, resumen de resultados, `AppUrls` y validación de ViewModels.
- **Integración**: repositorios, contadores de intentos y bandeja de salida contra un MySQL 8.4 efímero, y el pipeline HTTP completo con `WebApplicationFactory`: sondas de salud, autorización, login con sesión en BD, antiforgery, el perfil público y la vuelta a la encuesta tras el acceso, el límite de intentos y los flujos de punta a punta (registro → confirmación → login, reenvío de la confirmación, restablecimiento de contraseña y cambio de correo, leyendo los enlaces de los correos capturados).

## Integración continua

En cada push a `master`, en cada pull request y una vez por semana, GitHub Actions ejecuta:

| Workflow / job                     | Qué hace                                                                                         |
|------------------------------------|--------------------------------------------------------------------------------------------------|
| `ci.yml` · `pruebas-unitarias`     | Restaura en modo *locked* (falla si NuGetAudit detecta una vulnerabilidad), compila con `-warnaserror` y ejecuta las unitarias |
| `ci.yml` · `pruebas-integracion`   | Ejecuta las pruebas de integración con Testcontainers                                            |
| `ci.yml` · `imagen`                | Construye la imagen Docker y la escanea con Trivy (falla con vulnerabilidades altas o críticas corregibles) |
| `codeql.yml`                       | Análisis estático de seguridad (CodeQL) en cada cambio y semanalmente                            |

Las versiones exactas de todas las dependencias (incluidas las transitivas) están fijadas en los `packages.lock.json`, y las acciones de GitHub por SHA (con la versión en un comentario). Dependabot ([dependabot.yml](.github/dependabot.yml)) propone cada semana actualizaciones de NuGet, de las imágenes del Dockerfile y de Docker Compose, y de GitHub Actions. Los PR de versiones menores y de parche se fusionan solos cuando el CI pasa ([dependabot-auto-merge.yml](.github/workflows/dependabot-auto-merge.yml)), y sus ramas se borran cada semana; los de versión mayor se revisan a mano.

## Base de datos

El esquema vive en [src/Encuestas.Web/Migrations](src/Encuestas.Web/Migrations) como scripts versionados que DbUp aplica al arrancar (MySQL 8.4, `utf8mb4`, InnoDB). Para evolucionar el esquema, agrega un script nuevo (`0004_...sql`); nunca edites uno ya aplicado:

| Tabla              | Contenido                                                             | Relaciones                                       |
|--------------------|-----------------------------------------------------------------------|--------------------------------------------------|
| `a_users`          | Cuentas: correo, correo pendiente, confirmación, hash y sello         | —                                                |
| `a_users_profiles` | Perfil público: usuario y nombre                                      | 1–1 con `a_users` (cascada)                      |
| `a_polls`          | Encuestas: título, descripción, posición                              | N–1 con `a_users_profiles` (cascada)             |
| `a_answers`        | Respuestas: estrellas (1–5) y comentario, únicas por usuario/encuesta | N–1 con `a_polls` y `a_users_profiles` (cascada) |
| `a_sessions`       | Sesiones de autenticación (ticket serializado y caducidad)            | N–1 con `a_users` (cascada)                      |
| `a_outbox`         | Correos pendientes de envío, con intentos y próximo reintento         | —                                                |
| `a_attempt_counters` | Contadores de ventana fija del rate limiting y del bloqueo por cuenta | —                                              |

Un servicio en segundo plano (`DatabaseCleanupService`) borra cada hora las sesiones vencidas, los contadores fuera de su ventana y los correos que agotaron sus reintentos hace más de una semana.

Para regenerar la base de datos desde cero (las migraciones se reaplican al arrancar la app, y los datos demo si corre en Development):

```bash
docker compose down -v && docker compose up -d
```

## Decisiones de diseño

Las decisiones principales (y las alternativas descartadas) están en [docs/decisiones.md](docs/decisiones.md).

## Licencia

[MIT](LICENSE).
