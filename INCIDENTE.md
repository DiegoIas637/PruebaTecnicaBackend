# Incidente: TUB-209 llegó a la báscula con 119 kg de exceso (R03, 12 de noviembre de 2026)

## Resumen

El carrotanque TUB-209 (capacidad 20.000 L, carga útil 20.500 kg) llegó a la planta con 20.619 kg netos: 119 kg sobre su carga útil. Quedó inmovilizado 38 minutos y se descartaron los 610 L del tanque T-0188 (pérdida de 1.329.800 COP).

**Causa raíz:** la regla de capacidad de la v1, en el servidor, solo comparaba litros acumulados contra la capacidad en litros. Ignoraba la carga útil en kilogramos. Con una densidad de 1,032 kg/L, los 20.500 kg de carga útil se agotan en 19.864 L, antes de los 20.000 L de capacidad. La API aceptó 19.980 L y la tablet mostró lo que la API le devolvió.

**Capa:** servidor, regla de negocio de la API (validación de capacidad). El cliente no tuvo un defecto propio: mostró fielmente el restante equivocado que calculó el servidor.

## Datos de los registros

| Hora | Fuente | Hecho |
|---|---|---|
| 04:00:02 | tarea | Carga por viaje en R03: p50 de 17.900 L en septiembre, 19.150 L en octubre y 19.850 L en noviembre (máximo 20.000 L) |
| 04:00:03 | tarea | Alertas de exceso de peso en planta: 0 en septiembre, 3 en octubre, 5 en noviembre |
| 07:58:18 | api | Tras T-0171, acumulado 19.370 L y restante 630 L |
| 08:31:44 | api | Acepta T-0188 (610 L): acumulado 19.980 L, restante 20 L |
| 08:31:44 | api | `validacion_capacidad acumulado_l=19980 capacidad_l=20000 ok` |
| 10:24:12 | bascula | Neto 20.619 kg, carga útil 20.500 kg |
| 10:24:13 | bascula | Equivalente 19.979 L, declarado por la v1 19.980 L, diferencia -1 L |
| 10:24:30 | bascula | Exceso de 119 kg, vehículo inmovilizado |
| 11:03:40 | bascula | Tras retirar T-0188: neto 19.990 kg, OK |
| 11:04:06 | api | `version=v1 validacion_capacidad=litros` |

## Hipótesis y evidencia

### H1. El recolector sobrecargó (afirmación del coordinador) · Descartada

- Las 18 recolecciones del viaje pasaron por la API con respuesta 201. El cierre de ruta (08:32:30) reporta 18 recolecciones y 19.980 L, igual al acumulado de la API.
- La báscula midió el equivalente de 19.979 L contra 19.980 L declarados: el recolector cargó exactamente lo que registró. No hubo leche sin registrar.
- La tablet mostró 19.980/20.000 L (99,9 %) con 20 L restantes. El recolector siguió la herramienta.

### H2. La tabla de aforo está mal (sospecha de desarrollo) · Descartada

- Si el aforo sobreestimara o subestimara, el volumen declarado y el medido por la báscula diferirían. La diferencia fue de -1 L sobre 19.980 L, explicada por redondeo (20.619 kg / 1,032 = 19.979,7 L).
- Ese mismo día, TTS-385 (9.640 L) y TTR-412 (5.910 L) tuvieron diferencia 0 con aforos de otras fincas.
- Los kilos coinciden con los litros declarados por la densidad: 19.980 L × 1,032 = 20.619,4 kg, frente a 20.619 kg en la báscula.

### H3. Falla de infraestructura: servidor o báscula inestables · Descartada (infraestructura tenía razón)

- Métricas de la API estables todo el día: CPU de 9 a 10 %, pool de base de datos 2/20, p95 del POST de 76 a 82 ms.
- La báscula es consistente consigo misma: tras retirar 610 L, el neto bajó a 19.990 kg (19.370 L × 1,032 = 19.989,8 kg).
- La consulta lenta de las 08:41 (3,4 s) viene de una tarea programada de la sede, empezó después del cierre de ruta (08:32) y no toca el viaje.

### H4. Un reintento sin señal duplicó una recolección · Descartada

- A las 07:22:10 la tablet no tuvo señal con T-0163 y reintentó. La API registró un solo 201 para T-0163 (07:22:41) y el acumulado subió exactamente 940 L (de 17.710 a 18.650 L).

### H5. La API valida la capacidad solo en litros · Confirmada, causa raíz

- El registro `validacion_capacidad acumulado_l=19980 capacidad_l=20000 ok` compara solo litros, y la API confirma `validacion_capacidad=litros`.
- Antes de T-0188 había 19.370 L, es decir 19.989,8 kg. Quedaban 510,2 kg de carga útil, o 494 L. T-0188 traía 610 L (629,5 kg). Con la regla correcta no cabía; la v1 lo aceptó porque 19.980 ≤ 20.000.
- La tablet mostró 630 L restantes cuando en realidad quedaban 494 L.

## Por qué aparece ahora

En los tres carrotanques, la capacidad en litros por la densidad supera la carga útil, así que el peso limita antes que el volumen:

| Placa | Capacidad | Capacidad × 1,032 | Carga útil | Litros máximos por peso |
|---|---:|---:|---:|---:|
| TTR-412 | 6.000 L | 6.192 kg | 6.150 kg | 5.959 L |
| TTS-385 | 10.000 L | 10.320 kg | 10.300 kg | 9.980 L |
| TUB-209 | 20.000 L | 20.640 kg | 20.500 kg | 19.864 L |

Mientras los viajes se quedaban lejos del tope (p50 de 17.900 L en septiembre), la diferencia no se notaba. En temporada alta (octubre a diciembre) los viajes llegan casi llenos (p50 de 19.850 L en noviembre) y entran en la franja entre el límite por peso y el límite por volumen. Por eso las alertas de exceso de peso pasaron de 0 a 3 y luego a 5. El defecto existía desde antes y la temporada lo volvió frecuente.

## Cómo lo evita este corte

1. **Regla de dominio con las dos restricciones.** `TripLoad.Fits` exige que la suma no supere la capacidad en litros ni la carga útil en kilogramos (`Domain/Models/TripLoad.cs`).
2. **Restante honesto.** `restante_l` es el menor entre lo que permite el volumen y lo que permite el peso, y la API devuelve también `restante_kg`. Con este corte, la tablet habría mostrado 494 L y no 630 L.
3. **Verificación atómica.** El servidor verifica y acumula con un solo `UPDATE ... WHERE LoadedLiters + @l <= CapacityLiters AND LoadedGrams + @g <= PayloadGrams` (`Infrastructure/Repositories/TripRepository.cs`). Ni dos tablets ni un reintento pueden pasar la validación con el mismo saldo.
4. **Segunda barrera en la base de datos.** El CHECK constraint `CK_Trips_LoadWithinLimits` rechaza cualquier carga sobre los límites, aunque el error venga de otro sistema o de SQL directo.
5. **Kilos sin redondeo acumulado.** El peso se lleva en gramos enteros (litros × 1.032 g/L).
6. **Pruebas.** `TripLoadTests.Incident_R03_v1_accepted_610_liters_that_exceeded_payload` reproduce el caso. El escenario del viaje V-R07-1119 rechaza con 409 la medición 2 por peso (quedan 98 L de 139 por volumen), y hay pruebas de los CHECK constraints.

## Acciones recomendadas fuera del corte

- Publicar el corte también en R03 y en todas las rutas antes del pico de diciembre.
- Contrastar a diario el neto de la báscula con los kilos declarados por viaje, y alertar si la diferencia supera un umbral.
- Validar la densidad de 1,032 kg/L con laboratorio: si la densidad real varía, conviene un margen de seguridad configurable (ver RIESGOS.md, R-01).
