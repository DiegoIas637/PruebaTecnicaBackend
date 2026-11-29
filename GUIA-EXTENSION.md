# Guía de extensión: agregar un tipo de leche (leche de cabra)

Esta guía es para un desarrollador recién llegado. Al terminar, un viaje de leche de cabra calculará su peso y su valor con la densidad y el precio de la cabra, sin cambiar las reglas de negocio.

## Cómo está modelado hoy

- Cada **viaje** tiene un tipo de leche (`Trips.MilkType`). Todas las recolecciones del viaje usan ese tipo.
- Un **tipo de leche** es una fila de la tabla `MilkTypes` y un objeto `MilkType` en el dominio (`Domain/Models/MilkType.cs`):

| Columna | Uso | Vaca |
|---|---|---:|
| `Code` | Identificador | `VACA` |
| `DensityGramsPerLiter` | Peso de un litro, en gramos | 1032 |
| `PriceCopPerLiter` | Precio por litro recolectado | 2180 |
| `ColdBonusCopPerLiter` | Bonificación por frío por litro | 30 |
| `ColdBonusMaxTemperatureC` | Temperatura máxima con bonificación | 4.0 |
| `MaxAcceptedTemperatureC` | Por encima de esta temperatura no se recolecta (motivo `TEMPERATURA`) | 6.0 |

- Las reglas (`Domain/Models/CollectionPolicy.cs`, `TripLoad.cs`) reciben el `MilkType` y no conocen ningún tipo concreto. Por eso agregar la cabra **no requiere cambiar código del dominio ni de la aplicación**.
- `CatalogRepository` carga los tipos de leche y los tanques en memoria por 10 minutos (`Cache:CatalogDurationSeconds`).

## Backend

### 1. Confirme los parámetros con negocio

Antes de escribir nada, pida por escrito: la densidad en g/L, el precio por litro, si hay bonificación por frío (valor y temperatura) y la temperatura máxima aceptada. Si alguno no aplica, use 0 para la bonificación. No invente valores: la densidad decide si un viaje cabe en el carrotanque.

### 2. Cree el script de datos

Cree `scripts/06_seed_milk_type_goat.sql`, siguiendo el estilo de `03_seed_catalog.sql`: `USE`, `MERGE` (para que se pueda ejecutar dos veces) y `GO`. Reemplace los valores de ejemplo por los confirmados en el paso 1.

```sql
USE [MilkCollectionDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

MERGE [dbo].[MilkTypes] AS target
USING (VALUES
    ('CABRA', 1030, 3000, 0, 4.0, 6.0)
) AS source ([Code], [DensityGramsPerLiter], [PriceCopPerLiter], [ColdBonusCopPerLiter], [ColdBonusMaxTemperatureC], [MaxAcceptedTemperatureC])
ON target.[Code] = source.[Code]
WHEN NOT MATCHED THEN
    INSERT ([Code], [DensityGramsPerLiter], [PriceCopPerLiter], [ColdBonusCopPerLiter], [ColdBonusMaxTemperatureC], [MaxAcceptedTemperatureC])
    VALUES (source.[Code], source.[DensityGramsPerLiter], source.[PriceCopPerLiter], source.[ColdBonusCopPerLiter], source.[ColdBonusMaxTemperatureC], source.[MaxAcceptedTemperatureC]);
GO
```

Los CHECK constraints de `MilkTypes` rechazan densidades no positivas y precios negativos.

### 3. Cree los viajes de cabra

Los viajes de cabra se crean con `MilkType = 'CABRA'`. La llave foránea `FK_Trips_MilkTypes_MilkType` impide crear un viaje con un tipo que no existe. Los tanques y sus tablas de aforo se cargan igual que en `03_seed_catalog.sql`.

### 4. Agregue pruebas

1. **Unitaria del dominio.** En `Application.Tests/Domain/DomainTests.cs` ya existe `A_different_milk_type_changes_weight_and_price_without_touching_rules`. Agregue un caso con los valores reales de la cabra: litros, gramos (litros × densidad) y valor.
2. **De integración.** En `Application.Tests/Integration`, cree una prueba que inserte un viaje `CABRA` con `TestDatabase.ExecuteAsync` y registre una recolección. Verifique `kg`, `valor_cop` y que `restante_l` use la densidad de la cabra. Las pruebas ejecutan todos los scripts `0*.sql` de `scripts/` en orden, así que su script 06 queda probado también.
3. Ejecute `dotnet test PruebaTecnicaBackend.slnx`. Todo debe pasar.

### 5. Despliegue

1. Ejecute `06_seed_milk_type_goat.sql` en la base del ambiente.
2. Reinicie la API o espere 10 minutos a que venza la caché del catálogo.

### Cuándo sí hay que tocar código

| Si negocio pide... | Qué cambiar |
|---|---|
| Que un tanque solo reciba un tipo de leche | Agregar `MilkType` a `FarmTankEntity`, una migración nueva (ver `Infrastructure/Readme.md`) y validar en `CollectionService.RegisterAsync` que el tanque y el viaje tengan el mismo tipo (error 400 o 404). |
| Otra regla de precio (por ejemplo, por sólidos o por calidad) | Cambiar `MilkType.ValueCop` y sus pruebas. No ponga `if (code == "CABRA")`: agregue el parámetro a `MilkTypes`. |
| Mostrar el tipo de leche en la API | Agregar un campo al DTO `TripLoadResponse` (por ejemplo `tipo_leche`) en `Application/DTOs/CollectionDtos.cs`. Es un cambio de contrato: avise al equipo del cliente. |

## Cliente (tablet)

El contrato de la API no cambia con la cabra. Para que el cliente funcione sin cambios con cualquier tipo de leche:

1. **No calcule kilos ni precios con constantes.** Muestre `kg`, `valor_cop`, `restante_l` y `restante_kg` tal como los devuelve la API. Si el cliente necesita estimar sin señal (riesgo R-02), pida la densidad y el precio al servidor junto con los datos del viaje y guárdelos en memoria durante el viaje, nunca escritos en el código.
2. **No asuma 6.0 °C** para validar la temperatura en el formulario: el rango del contrato es -5.0 a 40.0 °C. El rechazo por temperatura depende del tipo de leche y lo decide el servidor.
3. **Textos.** Si la pantalla muestra el tipo de leche, agregue la etiqueta "Cabra" junto a "Vaca" en el sistema de textos del cliente.
4. **Pruebas del cliente.** Agregue un caso con la respuesta de un viaje de cabra (otra densidad) y verifique que la barra de carga use `restante_kg` y `restante_l` de la respuesta.

## Lista de verificación

- [ ] Parámetros de la cabra confirmados por negocio
- [ ] `scripts/06_seed_milk_type_goat.sql` creado y ejecutable dos veces
- [ ] Prueba unitaria con los valores reales
- [ ] Prueba de integración de un viaje `CABRA`
- [ ] `dotnet test` en verde
- [ ] Cliente sin densidades ni precios en el código
- [ ] Script ejecutado en el ambiente y caché del catálogo renovada
