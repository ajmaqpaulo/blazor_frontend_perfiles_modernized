# Perfiles, S. A. — Sistema de Control Administrativo

Modernization of the legacy **PERFILES** WebForms application to a clean
**.NET 10 + Blazor Server + Minimal API + Dapper** stack while preserving the
SQL Server schema and stored procedures intact.

This is a **monorepo mirrored to two GitHub repositories** for split CI / CD
perspectives:

- **Backend (Minimal API)** — `dotnet_backend_perfiles_modernized`
- **Frontend (Blazor Server)** — `blazor_frontend_perfiles_modernized`

Both repos contain the full solution and are buildable end-to-end; the split
is organizational, not architectural.

---

## Requirement summary

The original spec (a technical interview for PERFILES, S. A.) asked for an
administrative system with:

| Requirement | Implementation in this codebase |
|---|---|
| Empleados CRUD por departamento | `Perfiles.Web/Components/Pages/Empleados` + `Perfiles.Api/Endpoints/EmpleadoEndpoints.cs` |
| Edad calculada **en tiempo real** desde fecha de nacimiento | `Form.razor` con `@bind-Value:after="Recalcular"` |
| Tiempo laborando (años / meses / días) calculado desde fecha de ingreso | `Form.razor` + SP `SP_SSASA_EMPLEADO_OBTENER` lo precalcula |
| Direccion y NIT **no obligatorios** | Marcado en el form con etiqueta `(opcional)` |
| Empleado pertenece a **un solo** departamento | FK + validacion en service |
| Departamentos CRUD + habilitar / deshabilitar | `Departamentos/Index.razor` + `Form.razor` |
| **Cascade**: depto deshabilitado => empleados a inactivo | SP `SP_SSASA_DEPARTAMENTO_CAMBIAR_ESTADO` lo hace en una sola transaccion |
| Reporte de empleados con filtro por **rango de fechas de ingreso** | `Empleados/Reporte.razor` |
| Servicio web REST | ASP.NET Core Minimal API + JWT |
| Tablas + stored procedures SQL Server | `legacy-schema.sql` (script de la base de datos) |
| Validacion de campos | `EmpleadoService.Validar` / `DepartamentoService.Validar` |
| CSS + diseño formal | `wwwroot/css/app.css` — tema corporativo con Arial |
| Convencion de nombres (PascalCase C# / UPPER_SNAKE SQL) | Aplicada |
| SOLID | DI + interfaces + SRP por capa |

The original spec required **ASP.NET WebForms** (4.x) without ORM. This
modernization keeps the same SQL Server database (tables + stored procedures
unchanged) and replaces the runtime with .NET 10. The legacy WebForms project
lives in a sibling folder (`PERFILES_SSASA/`) and is intentionally untouched
as a "before" reference.

---

## Architecture

```
                 browser
                    │
                    ▼
   ┌──────────────────────────────────────┐
   │  Perfiles.Web  (Blazor Server :5230) │
   │  - ApiClient (HttpClient + Polly)    │
   │  - TokenStore (JWT in memory)        │
   │  - AuthenticationStateProvider       │
   └──────────────────┬───────────────────┘
                      │ REST + JWT Bearer
                      ▼
   ┌──────────────────────────────────────┐
   │  Perfiles.Api  (Minimal API :5130)   │
   │  - Endpoints (Auth, Empleado, Depto) │
   │  - JwtTokenService                   │
   │  - DomainExceptionMiddleware         │
   │  - prometheus-net + health probes    │
   └──────────────────┬───────────────────┘
                      │
                      ▼
            ┌────────────────────┐
            │  Perfiles.Negocio  │  IEmpleadoService · IDepartamentoService · IAutenticacionService
            └─────────┬──────────┘
                      │
                      ▼
            ┌────────────────────┐
            │  Perfiles.Datos    │  Dapper + SqlClient + Polly circuit breaker
            └─────────┬──────────┘
                      │
                      ▼
            SQL Server :14333
            (legacy SPs: SP_SSASA_*)
```

---

## Stack

- **.NET 10**
- **ASP.NET Core 10** (Minimal API)
- **Blazor Server** (`InteractiveServer` globally on Routes)
- **Dapper** with `MatchNamesWithUnderscores = true` for `ID_EMPLEADO -> IdEmpleado` auto-mapping
- **Microsoft.Data.SqlClient**
- **BCrypt.Net-Next** for password hashing
- **System.IdentityModel.Tokens.Jwt** (HS256, configurable via env)
- **Serilog** structured logging + correlation id
- **prometheus-net** at `/metrics`
- **Polly** circuit breaker (data + HTTP)
- **xUnit + Moq** for negocio tests

---

## Project layout

```
perfiles-modernized/
├── src/
│   ├── Perfiles.Comun/        ExcepcionBase + RespuestaApi + AsciiBanner
│   ├── Perfiles.Entidades/    Empleado · Departamento · Usuario · LoginRequest
│   ├── Perfiles.Datos/        ConexionFactory + Repositorios (Dapper + SPs)
│   ├── Perfiles.Negocio/      Contratos + Servicios + validacion
│   ├── Perfiles.Api/          Endpoints + Auth/JwtTokenService + Middleware
│   └── Perfiles.Web/          Blazor Server + ApiClient + paginas
├── tests/
│   └── Perfiles.Negocio.Tests/  xUnit + Moq
├── Dockerfile.api
├── Dockerfile.web
├── docker-compose.yml         SQL Server 2022 + Api + Web
├── legacy-schema.sql          Tablas + stored procedures del legacy
└── Perfiles.sln
```

---

## Requirements

- **.NET 10 SDK** (the project targets `net10.0`; if you only have .NET 9 SDK,
  edit `Directory.Build.props` to set `<TargetFramework>net9.0</TargetFramework>`)
- **SQL Server 2022** with the database `PERFILES_SA_DB` (script in
  `legacy-schema.sql`)
- **Docker Desktop** if you want the one-command setup
- Node / Python NOT required

---

## Quick start (Docker)

```bash
docker compose up --build
```

This brings up SQL Server 2022, runs the legacy schema script, builds both
.NET projects in containers, and starts:

| Service | URL |
|---|---|
| Web (Blazor) | http://localhost:5230 |
| Api (Swagger) | http://localhost:5130/swagger |
| Api health | http://localhost:5130/health/live |
| Api metrics | http://localhost:5130/metrics |
| SQL Server | localhost:14333 (sa / `Strong!Passw0rd`) |

---

## Quick start (native)

```bash
# 1) SQL Server in Docker just for the DB
docker run -d --name perfiles-sql -p 14333:1433 \
  -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Strong!Passw0rd' \
  -e MSSQL_PID=Developer \
  mcr.microsoft.com/mssql/server:2022-latest

# 2) Create DB + apply schema
docker exec perfiles-sql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'Strong!Passw0rd' -No \
  -Q "CREATE DATABASE PERFILES_SA_DB"
docker cp legacy-schema.sql perfiles-sql:/tmp/schema.sql
docker exec perfiles-sql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'Strong!Passw0rd' -No \
  -d PERFILES_SA_DB -i /tmp/schema.sql

# 3) Seed demo user (BCrypt hash for password "admin")
docker exec perfiles-sql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'Strong!Passw0rd' -No -d PERFILES_SA_DB -Q "
INSERT INTO SSASA_USUARIO (USUARIO, EMAIL, PASSWORD_HASH, PASSWORD_SALT, NOMBRES, ACTIVO, INTENTOS_FALLIDOS, FECHA_CREACION)
VALUES ('ajmaq', 'paulo@perfiles.com',
        '\$2b\$10\$B7dPObEoh6tlBOty12R0j.aAirRnwQ.cYguWeX4uXlZbHWeakwqpK',
        '', 'Paulo Andrade', 1, 0, GETDATE())"

# 4) Run both projects (two terminals)
dotnet run --project src/Perfiles.Api    # :5130
dotnet run --project src/Perfiles.Web    # :5230
```

Demo login: **`ajmaq` / `admin`**

---

## Endpoints (Api)

| Method | Path | Auth | Purpose |
|---|---|---|---|
| `POST` | `/api/autenticacion/login` | none | Returns JWT + user metadata |
| `GET` | `/api/empleado/?estado=N&nombre=...` | Bearer | List empleados (estado: 0=all, 1=active, 2=inactive) |
| `GET` | `/api/empleado/{id}` | Bearer | Single empleado |
| `POST` | `/api/empleado/` | Bearer | Create |
| `PUT` | `/api/empleado/{id}` | Bearer | Update |
| `PATCH` | `/api/empleado/{id}/estado` | Bearer | Activate / deactivate |
| `GET` | `/api/empleado/reporte?...` | Bearer | Report with date range filter |
| `GET` | `/api/departamento/?estado=N` | Bearer | List departments |
| `GET` | `/api/departamento/{id}` | Bearer | Single department |
| `POST` | `/api/departamento/` | Bearer | Create |
| `PUT` | `/api/departamento/{id}` | Bearer | Update |
| `PATCH` | `/api/departamento/{id}/estado` | Bearer | Habilitar / deshabilitar (cascades to empleados) |
| `GET` | `/health/live` / `/health/ready` | none | Probes |
| `GET` | `/metrics` | none | Prometheus scrape |
| `GET` | `/swagger` | none | API documentation |

---

## Stable error codes

| HTTP | code | When |
|---|---|---|
| 400 | `ERR_VALIDACION` | Field-level errors (campo + mensaje) |
| 401 | `ERR_CREDENCIALES_INVALIDAS` | Login failed |
| 404 | `ERR_NO_ENCONTRADO` | Empleado / departamento not found |
| 409 | `ERR_CONFLICTO` | Concurrency / unique violation |
| 500 | `ERR_INTERNO` | Anything else |

---

## Configuration

| Var | Default | Purpose |
|---|---|---|
| `BaseDatos__ConnectionString` | local SQL Server | SQL Server connection |
| `BaseDatos__CommandTimeoutSeconds` | `30` | Dapper command timeout |
| `Jwt__ClaveSecreta` | `dev-only-do-not-use-in-prod-min-32-chars` | HS256 signing key |
| `Jwt__MinutosVigencia` | `60` | Token lifetime |
| `Cors__Origenes__0` | `http://localhost:5230` | Allowed origin for the Web |
| `Api__BaseUrl` (Web) | `http://localhost:5130` | Api URL the Blazor client calls |

---

## Tests

```bash
dotnet test
```

Currently covers `EmpleadoService.Validar` paths with mocked
`EmpleadoRepositorio` (xUnit + Moq).

---

## License

MIT — see `LICENSE`.

## Author

Paulo Andrade
