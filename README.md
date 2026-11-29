# Recolección de leche · Corte vertical R07 (backend)

API para registrar las recolecciones de leche de un viaje y consultar la carga del carrotanque. Prueba técnica DS-FS-20261119-u2pz para Lácteos Río Suárez S. A. S. Este repositorio contiene solo el backend; el cliente de la tablet vive en otro repositorio.

## Requisitos

- .NET SDK 10
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`), con autenticación de Windows
- `sqlcmd` (para ejecutar los scripts desde la consola) o SQL Server Management Studio
- Node.js 20 o superior, solo para la medición de rendimiento

## Instalar

```powershell
git clone <repositorio>
cd PruebaTecnicaBackend
dotnet restore PruebaTecnicaBackend.slnx
cd API; dotnet tool restore; cd ..
```

## Crear la base de datos

Ejecute los scripts de `scripts/` en orden. El detalle está en [scripts/README.md](scripts/README.md).

```powershell
Get-ChildItem .\scripts\0*.sql | Sort-Object Name | ForEach-Object {
    sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i $_.FullName
}
```

| Script | Qué hace |
|---|---|
| `01_create_database.sql` | Crea `MilkCollectionDb` |
| `02_schema.sql` | Tablas, índices, restricciones y trigger de inmutabilidad (generado desde las migraciones de EF Core) |
| `03_seed_catalog.sql` | Tipo de leche, carrotanques, tanques y tablas de aforo |
| `04_seed_users.sql` | Usuarios de desarrollo con contraseña en BCrypt |
| `05_seed_demo_trip.sql` | Viaje `V-R07-1119` con sus 5 recolecciones previas |

## Ejecutar

```powershell
dotnet run --project API
```

- API: `http://localhost:5155` (perfil `https`: `https://localhost:7065`)
- Swagger UI: `http://localhost:5155/swagger` (solo en desarrollo)
- Documento OpenAPI: `http://localhost:5155/openapi/v1.json`
- `API/API.http` tiene las tres peticiones listas para Visual Studio o VS Code.

La cadena de conexión está en `API/appsettings.json` (`ConnectionStrings:Default`). La clave para firmar los tokens de desarrollo está en `API/appsettings.Development.json`; en otros ambientes se entrega con la variable `Jwt__SigningKey` y la API no arranca sin ella.

## Probar

```powershell
dotnet test PruebaTecnicaBackend.slnx
```

Un solo comando ejecuta las 110 pruebas (unas 27 s). Las de integración crean una base temporal en LocalDB con los mismos scripts de `scripts/`, trabajan sobre una copia del viaje `V-R07-1119` por prueba y borran la base al terminar.

## Medir rendimiento

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i .\scripts\performance\seed_performance_data.sql
$env:ASPNETCORE_ENVIRONMENT = "Development"; $env:ASPNETCORE_URLS = "http://localhost:5199"
dotnet run --project API -c Release --no-launch-profile
node performance/measure.mjs http://localhost:5199 20
```

El script inicia sesión, envía 1.400 POST repartidos en 20 viajes, 200 POST concurrentes sobre un mismo viaje y 700 GET, y compara el p95 con los objetivos del enunciado. Resultado en LocalDB con 40.000 recolecciones de historial:

| Medición | p95 | Objetivo |
|---|---:|---:|
| POST repartido en 20 viajes | 49 ms | ≤ 300 ms |
| POST concurrente sobre 1 viaje | 57 ms | ≤ 300 ms |
| GET página (viaje de 70) | 49 ms | ≤ 250 ms |
| GET página filtrada por estado | 61 ms | ≤ 250 ms |

## Endpoints

| Método | Ruta | Acceso |
|---|---|---|
| `POST` | `/api/v1/sesiones` | Anónimo. Devuelve el token Bearer |
| `POST` | `/api/v1/viajes/{viaje}/recolecciones` | Solo RECOLECTOR de la ruta del viaje |
| `GET` | `/api/v1/viajes/{viaje}/recolecciones?estado=&pagina=&tamano=` | Usuarios de la ruta del viaje |

## Usuarios de desarrollo

| Usuario | Contraseña | Rol | Ruta |
|---|---|---|---|
| `recolector.r07` | `Recolector.R07!` | RECOLECTOR | R07 |
| `coordinador.r07` | `Coordinador.R07!` | COORDINADOR_ACOPIO | R07 |
| `recolector.r03` | `Recolector.R03!` | RECOLECTOR | R03 |

## Estructura

```
API/                 Controllers, Middlewares, Program.cs, appsettings, dotnet-tools.json
Application/         Configurations, DTOs, Exceptions, Interfaces, Services
Application.Tests/   Pruebas unitarias, de integración (LocalDB) y de arquitectura
Domain/              Models (reglas de negocio) e Interfaces (repositorios)
Infrastructure/      Common, Configuration, Context, DTOs, Entities, Interfaces, Migrations, Repositories, Services
scripts/             Scripts de SQL Server en orden
performance/         Medición de rendimiento
```

## Documentos

- [DECISIONES.md](DECISIONES.md): decisiones, alternativas y supuestos
- [INCIDENTE.md](INCIDENTE.md): análisis del incidente del TUB-209
- [RIESGOS.md](RIESGOS.md): riesgos técnicos
- [GUIA-EXTENSION.md](GUIA-EXTENSION.md): cómo agregar leche de cabra
