# Scripts de SQL Server

Ejecútelos en este orden sobre `(localdb)\MSSQLLocalDB` con autenticación de Windows. Todos se pueden volver a ejecutar sin duplicar datos.

| Orden | Script | Qué hace |
|---|---|---|
| 1 | `01_create_database.sql` | Crea la base `MilkCollectionDb` y activa `READ_COMMITTED_SNAPSHOT`. |
| 2 | `02_schema.sql` | Crea tablas, índices, restricciones `CHECK` y el trigger que impide modificar o borrar recolecciones. Se genera desde las migraciones de EF Core. |
| 3 | `03_seed_catalog.sql` | Carga el tipo de leche `VACA`, los 3 carrotanques, los tanques de la ruta R07 (y uno de R03) con sus tablas de aforo. |
| 4 | `04_seed_users.sql` | Crea los usuarios de desarrollo con la contraseña guardada como hash BCrypt (factor 12). |
| 5 | `05_seed_demo_trip.sql` | Crea el viaje `V-R07-1119` con sus 5 recolecciones previas (5700 L). |

`performance/seed_performance_data.sql` no hace parte del orden: solo se usa para medir rendimiento. Agrega 21 viajes vacíos (`V-PERF-01` a `V-PERF-21`) y 40.000 recolecciones de historial en la ruta R03.

## Desde la consola

```powershell
$server = "(localdb)\MSSQLLocalDB"
Get-ChildItem .\scripts\0*.sql | Sort-Object Name | ForEach-Object {
    sqlcmd -S $server -E -b -i $_.FullName
}
```

## Desde SQL Server Management Studio

Conéctese a `(localdb)\MSSQLLocalDB` con autenticación de Windows, abra cada script en orden y ejecútelo con F5. Cada script cambia a la base correcta con `USE`.

## Usuarios de desarrollo

Solo existen para desarrollo y pruebas. No los cargue en otros ambientes.

| Usuario | Contraseña | Rol | Ruta |
|---|---|---|---|
| `recolector.r07` | `Recolector.R07!` | RECOLECTOR | R07 |
| `coordinador.r07` | `Coordinador.R07!` | COORDINADOR_ACOPIO | R07 |
| `recolector.r03` | `Recolector.R03!` | RECOLECTOR | R03 |
