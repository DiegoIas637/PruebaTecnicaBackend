# Infrastructure

Implementa los puertos de `Domain/Interfaces` y `Application/Interfaces` con SQL Server, EF Core, IMemoryCache, BCrypt y JWT.

| Carpeta | Contenido |
|---|---|
| `Common` | Mapeo entidad ↔ modelo de dominio, códigos de error de SQL Server y claves de caché. |
| `Configuration` | Registro de dependencias (`AddInfrastructure`), opciones (`Jwt`, `Cache`, `PasswordHashing`) y configuración de cada entidad de EF Core. |
| `Context` | `AppDbContext` y la fábrica de diseño que usa `dotnet ef`. |
| `DTOs` | `CatalogSnapshot`: el catálogo de tanques y tipos de leche que se guarda en memoria. |
| `Entities` | Tablas de la base de datos. No se exponen fuera de esta capa. |
| `Interfaces` | Contratos internos de la capa, como `ITripCacheInvalidator`. |
| `Migrations` | Migraciones de EF Core. Son la fuente del script `scripts/02_schema.sql`. |
| `Repositories` | `TripRepository` (verifica y acumula la carga en una sola sentencia), `CachedTripRepository`, `CatalogRepository` y `UserRepository`. |
| `Services` | `BCryptPasswordHasher`, `JwtTokenService` y `TripCacheInvalidator`. |

## Base de datos

- Motor: SQL Server. En desarrollo, `(localdb)\MSSQLLocalDB` con autenticación de Windows (`Trusted_Connection=True`).
- Base: `MilkCollectionDb`. Cadena de conexión: `ConnectionStrings:Default` en `API/appsettings.json`.
- La API no crea ni migra la base al arrancar. Se prepara con los scripts de `scripts/`, en orden.

## Cambiar el esquema

1. Modifique la entidad en `Entities` y su configuración en `Configuration/EntityConfigurations.cs`.
2. Cree la migración desde la carpeta `API`:

   ```powershell
   dotnet tool restore
   dotnet ef migrations add <NombreDelCambio> --project ..\Infrastructure --startup-project . --output-dir Migrations
   ```

3. Regenere el script idempotente del esquema:

   ```powershell
   dotnet ef migrations script --idempotent --project ..\Infrastructure --startup-project . --output ..\scripts\02_schema.sql
   ```

4. Agregue de nuevo estas dos líneas al inicio de `scripts/02_schema.sql`, porque el comando no las genera:

   ```sql
   USE [MilkCollectionDb];
   GO
   ```

5. Ejecute `dotnet test`. Las pruebas de integración crean una base temporal en LocalDB con los scripts de `scripts/`, así que también validan el script nuevo.

Las sentencias que EF no genera, como el trigger `TR_Collections_Immutable`, van en la migración con `migrationBuilder.Sql(...)`. Use `EXEC(N'...')` cuando la sentencia deba ser la primera de su lote (`CREATE TRIGGER`, `CREATE VIEW`), porque el script idempotente la envuelve en un bloque `IF`.
