# Registro de decisiones — DS-FS-20261119-u2pz

Inicio: <completar hh:mm> · Fin de la Parte 1: 18:51 (commit `0cb5232`) · Fin: <completar hh:mm>

## Supuestos

| # | Supuesto | Por qué lo asumí | Qué cambiaría si es falso |
|---|---|---|---|
| S-01 | .NET 10 con ASP.NET Core y SQL Server están entre las tecnologías aprobadas por IAS. | El repositorio ya venía con un proyecto ASP.NET Core y el entorno tiene SQL Server LocalDB. | Cambiaría el stack; las reglas del dominio no dependen de él. |
| S-02 | La densidad de 1,032 kg/L aplica a toda la leche de vaca y no varía por finca ni por temperatura. | El glosario la da como valor único. | Habría que guardar la densidad por recolección o aplicar un margen de seguridad (RIESGOS R-01). |
| S-03 | Las 5 recolecciones previas de V-R07-1119 no tienen altura en el enunciado. Les asigné alturas sintéticas y usé la tabla de aforo de T-0377 para T-0101 a T-0130. | Solo se entregan los litros ya calculados. | Solo cambian los datos de `03_seed_catalog.sql` y `05_seed_demo_trip.sql`. |
| S-04 | El fin de medición de esas 5 recolecciones es 6 minutos antes de su hora de registro. | El enunciado no lo da y debe cumplir la vigencia de 20 min. | Solo cambia el script de datos. |
| S-05 | La vigencia de 20 min se mide entre `medicion_fin` y `registrada_en`, no contra la hora de llegada al servidor. | Un envío sin señal puede llegar hasta 3 horas después de confirmado y la medición seguía siendo válida al confirmarla. | Si se midiera contra la llegada, todo envío tardío se rechazaría. |
| S-06 | "No futura" es estricto: tolerancia de 0 s, configurable. | El contrato no da tolerancia. | Se sube `BusinessRules:ClockToleranceSeconds`. |
| S-07 | Una medición con altura igual a la primera fila de la tabla se recolecta; solo una altura menor da `ALTURA_MINIMA`. | El glosario dice "con una altura menor no hay leche medible". | Cambia una comparación en `CalibrationTable.IsBelowAgitator`. |
| S-08 | Una temperatura de exactamente 6.0 °C se recolecta; 6.1 °C no. Exactamente 4.0 °C recibe bonificación. | El glosario dice "mayor que 6.0" y "4.0 °C o menos". | Cambian dos comparaciones en `CollectionPolicy` y `MilkType`. |
| S-09 | Una recolección NO_RECOLECTADA se guarda y responde 201, y no consume capacidad. | El contrato incluye `estado` y `motivo` en la Recoleccion y el listado filtra por NO_RECOLECTADA. | Habría que responder 422 y no guardarla. |
| S-10 | Un viaje de otra ruta responde 404, no 403. | No revela qué viajes existen fuera de la ruta del usuario. | Cambia el mapeo en `CollectionService`. |
| S-11 | Un reintento con el mismo viaje, tanque y fin de medición es el mismo envío. | Un tanque no se mide dos veces en el mismo instante. | Haría falta una clave de idempotencia enviada por el cliente. |
| S-12 | El listado se ordena de la recolección más reciente a la más antigua. | El recolector necesita ver arriba lo último que registró. | Cambia el `OrderBy` y el índice. |
| S-13 | Los códigos de tanque son únicos en toda la cooperativa. | Están impresos en una placa. | La llave de `FarmTanks` pasaría a ser (ruta, código). |

## Decisiones

### D-01 ASP.NET Core 10 con controladores

- **Tema:** stack
- **Contexto:** el repositorio inicial era un proyecto ASP.NET Core con controladores.
- **Alternativas consideradas:** Minimal APIs: menos código, pero los filtros, la validación del modelo y los atributos de OpenAPI quedan dispersos. Otro lenguaje (Java o Node): descartado porque el proyecto ya existía en .NET.
- **Decisión:** ASP.NET Core 10 con controladores.
- **Por qué:** sigue la convención del repositorio y deja el contrato visible en atributos (`ProducesResponseType`, `FromQuery(Name = "estado")`).
- **Consecuencias y trade-offs:** algo más de ceremonia que Minimal APIs.
- **Dónde se ve:** `API/Controllers`.

### D-02 Solución en cinco proyectos: API, Application, Domain, Infrastructure y Application.Tests

- **Tema:** arquitectura
- **Contexto:** la estructura de capas debe ser fácil de defender y evolucionar. Pasó por un proyecto único, luego por puertos y adaptadores dentro de un proyecto, y quedó en proyectos separados.
- **Alternativas consideradas:** un solo proyecto con carpetas: más simple, pero nada impide que el dominio use EF Core. Hexagonal en un solo proyecto con una prueba de arquitectura: protege las dependencias solo en las pruebas. Microservicios: sin justificación para 2 endpoints y un equipo pequeño.
- **Decisión:** cinco proyectos. Domain no depende de nada. Application depende de Domain. Infrastructure depende de Application y Domain. API conecta todo.
- **Por qué:** el compilador hace cumplir la dirección de las dependencias, y la estructura es la convención del equipo.
- **Consecuencias y trade-offs:** más archivos y mapeos entidad ↔ modelo (`EntityMapper`). Se gana poder cambiar la persistencia sin tocar las reglas.
- **Dónde se ve:** `PruebaTecnicaBackend.slnx`; `Application.Tests/Architecture/ArchitectureTests.cs` verifica las referencias.

### D-03 SQL Server (LocalDB en desarrollo) con autenticación de Windows

- **Tema:** datos
- **Contexto:** hay escrituras concurrentes sobre el mismo viaje, 40.000 recolecciones de historial y la necesidad de transacciones y restricciones.
- **Alternativas consideradas:** SQLite (la primera versión): sin instalación, pero con un solo escritor; hubo que serializar las escrituras para cumplir el p95. PostgreSQL: igual de válido, pero no está instalado en el entorno.
- **Decisión:** SQL Server, con `(localdb)\MSSQLLocalDB` y `Trusted_Connection=True` en desarrollo.
- **Por qué:** bloqueo por fila, CHECK constraints, triggers y un motor de servidor real. La autenticación de Windows evita contraseñas en la cadena de conexión.
- **Consecuencias y trade-offs:** las pruebas de integración necesitan LocalDB (RIESGOS R-14).
- **Dónde se ve:** `API/appsettings.json`, `Infrastructure/Configuration/DependencyInjection.cs`.

### D-04 Esquema desde migraciones de EF Core, exportado a scripts idempotentes

- **Tema:** datos
- **Contexto:** se pidieron scripts de SQL Server para ejecutar en orden, y EF Core necesita conocer el esquema.
- **Alternativas consideradas:** scripts escritos a mano: duplican el modelo y se desalinean. `EnsureCreated` al arrancar: no deja historial ni sirve en producción. Migraciones aplicadas por la API al arrancar: la API necesitaría permisos de DDL.
- **Decisión:** la migración es la fuente. `02_schema.sql` se genera con `dotnet ef migrations script --idempotent`. Los datos van en scripts aparte (03 a 05). La API no migra al arrancar.
- **Por qué:** una sola fuente del esquema, y los scripts se pueden revisar y ejecutar con privilegios separados.
- **Consecuencias y trade-offs:** hay que regenerar `02_schema.sql` tras cada migración y volver a agregar el `USE` (documentado en `Infrastructure/Readme.md`).
- **Dónde se ve:** `Infrastructure/Migrations`, `scripts/`.

### D-05 "Cabe" valida litros y kilogramos

- **Tema:** diseño
- **Contexto:** causa raíz del incidente: la v1 solo validaba litros (INCIDENTE.md).
- **Alternativas consideradas:** convertir la carga útil a litros una vez por carrotanque: más simple, pero esconde la regla y cambia si cambia la densidad. Validar solo kilogramos: no cubre la capacidad en litros.
- **Decisión:** `TripLoad.Fits` exige las dos condiciones. `restante_l` es el menor entre lo que permite el volumen y lo que permite el peso.
- **Por qué:** es la definición de "cabe" del glosario. En los tres carrotanques el peso limita antes que el volumen.
- **Consecuencias y trade-offs:** ninguno relevante.
- **Dónde se ve:** `Domain/Models/TripLoad.cs`.

### D-06 Verificación y acumulado en un solo UPDATE condicional

- **Tema:** patrón
- **Contexto:** hasta 20 solicitudes concurrentes y reintentos. Leer, sumar y escribir por separado permite que dos envíos pasen con el mismo saldo.
- **Alternativas consideradas:** transacción `SERIALIZABLE` con lectura previa: correcta, pero bloquea más y puede producir interbloqueos. Concurrencia optimista con `rowversion`: obliga a reintentar en el código. Sumar el historial en cada POST: costoso y con la misma carrera.
- **Decisión:** `UPDATE Trips SET LoadedLiters += @l, LoadedGrams += @g WHERE Id = @id AND LoadedLiters + @l <= CapacityLiters AND LoadedGrams + @g <= PayloadGrams`, y el `INSERT` en la misma transacción. Si no actualiza ninguna fila, no cabe.
- **Por qué:** SQL Server bloquea la fila del viaje durante la sentencia, así que la verificación y la suma no se pueden intercalar.
- **Consecuencias y trade-offs:** los acumulados quedan desnormalizados en `Trips` (D-07).
- **Dónde se ve:** `Infrastructure/Repositories/TripRepository.cs`; prueba `Twenty_concurrent_requests_never_exceed_the_payload`.

### D-07 Acumulados desnormalizados en Trips y CHECK constraint

- **Tema:** datos
- **Contexto:** el GET debe devolver la carga en p95 ≤ 250 ms y el POST necesita el saldo.
- **Alternativas consideradas:** calcular la carga con `SUM` en cada consulta: siempre exacta, pero más costosa y sin una fila que bloquear. Vista indexada: compleja para este alcance.
- **Decisión:** `LoadedLiters` y `LoadedGrams` en `Trips`, protegidos por `CK_Trips_LoadWithinLimits`.
- **Por qué:** lectura O(1) de la carga, y la base de datos rechaza una sobrecarga aunque falle el código.
- **Consecuencias y trade-offs:** el acumulado debe mantenerse coherente con las recolecciones; solo lo modifica `TripRepository`.
- **Dónde se ve:** `Infrastructure/Configuration/EntityConfigurations.cs`; prueba `The_database_rejects_a_load_above_capacity_or_payload`.

### D-08 Aritmética entera: décimas de centímetro y gramos

- **Tema:** diseño
- **Contexto:** litros redondeados con la mitad hacia arriba, kilos con un decimal y comparaciones exactas contra la carga útil.
- **Alternativas consideradas:** `double`: errores de representación (20,9 no es exacto). `decimal` en todo: correcto pero más lento y con redondeos que hay que repetir en cada paso.
- **Decisión:** la interpolación usa alturas en décimas (enteros) y redondea con aritmética entera. El peso se guarda en gramos (`long`, litros × 1.032) y se convierte a kg con un decimal solo al responder.
- **Por qué:** los resultados son exactos y reproducibles: 20,9 cm en T-0412 da 161 L y 166,2 kg.
- **Consecuencias y trade-offs:** la densidad se expresa en g/L enteros.
- **Dónde se ve:** `Domain/Models/CalibrationTable.cs`, `Measurements.cs`.

### D-09 Orden de evaluación y recolecciones no recolectadas

- **Tema:** diseño
- **Contexto:** el glosario fija el orden: altura mínima, antibiótico y temperatura; solo después se verifica si cabe.
- **Alternativas consideradas:** devolver todos los motivos: el contrato tiene un solo `motivo`.
- **Decisión:** `CollectionPolicy.Evaluate` devuelve el primer motivo que se cumple. Una NO_RECOLECTADA tiene 0 litros y 0 pesos, se guarda y no consume capacidad. "No cabe" no se guarda y responde 409.
- **Por qué:** sigue el glosario y deja trazabilidad de las visitas en que no se recogió leche.
- **Consecuencias y trade-offs:** el 409 no deja registro en la base; queda en el log.
- **Dónde se ve:** `Domain/Models/CollectionPolicy.cs`; prueba `A_rejected_collection_uses_no_capacity_and_is_never_rejected_for_not_fitting`.

### D-10 Idempotencia por clave natural

- **Tema:** patrón
- **Contexto:** sin señal, la tablet reintenta, y el envío puede llegar hasta 3 horas después.
- **Alternativas consideradas:** encabezado `Idempotency-Key` generado por el cliente: más general, pero exige un cambio de contrato que el enunciado no da. Sin idempotencia: un reintento duplicaría la carga.
- **Decisión:** índice único (viaje, tanque, fin de medición). Un reintento devuelve 201 con la recolección existente y el encabezado `Idempotent-Replay: true`. Si dos reintentos llegan a la vez, el segundo choca con el índice, se deshace su transacción y se devuelve el primero.
- **Por qué:** funciona con el contrato actual y lo garantiza la base de datos.
- **Consecuencias y trade-offs:** dos mediciones del mismo tanque con el mismo segundo de fin se tratan como una (S-11). Las horas se truncan al segundo antes de comparar.
- **Dónde se ve:** `TripRepository.SaveAsync`, `RegistrationValidator`; prueba `An_identical_retry_returns_the_same_collection_and_does_not_double_the_load`.

### D-11 Inmutabilidad con trigger y validación en EF

- **Tema:** seguridad
- **Contexto:** "una recolección no se modifica ni se elimina".
- **Alternativas consideradas:** solo no exponer endpoints de edición: no protege contra SQL directo. Solo permisos `DENY UPDATE, DELETE`: depende de cómo se configure cada ambiente.
- **Decisión:** el trigger `TR_Collections_Immutable` lanza un error ante `UPDATE` o `DELETE`, y `AppDbContext` rechaza entidades modificadas o borradas.
- **Por qué:** defensa en dos capas.
- **Consecuencias y trade-offs:** las correcciones requerirán un registro de anulación (RIESGOS R-10). En producción se recomienda además `DENY UPDATE, DELETE` al usuario de la aplicación.
- **Dónde se ve:** migración `InitialCreate`; prueba `The_database_rejects_modifying_or_deleting_collections`.

### D-12 Errores de negocio como excepciones traducidas por un middleware

- **Tema:** diseño
- **Contexto:** el contrato pide 400 con errores por campo, 404, 409 con `restante_l` y 401 en el login.
- **Alternativas consideradas:** objetos de resultado (`Result<T>`): sin excepciones, pero cada controlador traduce a mano. `ProblemDetails`: estándar, pero no es el formato del contrato.
- **Decisión:** los servicios lanzan `ValidationException`, `NotFoundException`, `DoesNotFitException` e `InvalidCredentialsException`. `ExceptionHandlingMiddleware` las traduce al formato del contrato y responde 500 genérico para lo inesperado, sin detalles internos.
- **Por qué:** sigue la estructura del equipo (carpetas Exceptions y Middlewares) y deja los controladores en una línea.
- **Consecuencias y trade-offs:** las excepciones cuestan más que un valor de retorno, pero solo ocurren en errores.
- **Dónde se ve:** `Application/Exceptions`, `API/Middlewares/ExceptionHandlingMiddleware.cs`.

### D-13 Validación completa en el servidor y todos los errores juntos

- **Tema:** diseño
- **Contexto:** "los errores indican qué campo corregir", y la validación debe ser coherente con el cliente.
- **Alternativas consideradas:** DataAnnotations: no cubren reglas cruzadas (vigencia) ni dependientes del tanque (altura máxima). FluentValidation: otra dependencia para pocas reglas.
- **Decisión:** `RegistrationValidator` revisa todos los campos y devuelve todos los errores, con el nombre del campo del contrato y mensajes en español. Los errores de formato del JSON usan el mismo formato.
- **Por qué:** el recolector corrige todo de una vez y el cliente puede marcar cada campo.
- **Consecuencias y trade-offs:** la altura máxima se valida después, porque depende del tanque.
- **Dónde se ve:** `Application/Services/RegistrationValidator.cs`; prueba `All_errors_are_returned_together`.

### D-14 Instantes con desfase obligatorio y salida en hora de Colombia

- **Tema:** diseño
- **Contexto:** las horas llegan de una tablet y se comparan con el reloj del servidor.
- **Alternativas consideradas:** aceptar horas sin zona: el servidor tendría que adivinar la zona.
- **Decisión:** `ColombiaInstantConverter` exige `Z` o `±hh:mm` y responde en `-05:00`. Se guardan como `datetimeoffset`.
- **Por qué:** elimina la ambigüedad y coincide con los ejemplos del contrato.
- **Consecuencias y trade-offs:** un cliente que envíe horas sin desfase recibe 400.
- **Dónde se ve:** `Application/DTOs/ColombiaInstantConverter.cs`.

### D-15 Contrato en español, código en inglés

- **Tema:** otro
- **Contexto:** el contrato del enunciado está en español y el código se pidió en inglés.
- **Alternativas consideradas:** todo en español: no cumple la solicitud. Todo en inglés: rompe el contrato.
- **Decisión:** los nombres del JSON se fijan con `[JsonPropertyName]` y los valores (`NEGATIVO`, `NO_RECOLECTADA`) se traducen con `ContractValues`, que acepta solo los valores exactos del contrato.
- **Por qué:** el contrato no depende de cómo se llamen las clases, y `"Negative"` no se filtra como valor válido.
- **Consecuencias y trade-offs:** hay una tabla de traducción que mantener.
- **Dónde se ve:** `Application/DTOs`; prueba `Invalid_antibiotic` con `"Negative"`.

### D-16 Autenticación con usuarios, BCrypt y JWT (desviación del enunciado)

- **Tema:** seguridad
- **Contexto:** el enunciado pide simular la sesión y dice que solo existen dos endpoints. El equipo pidió usar BCrypt para las contraseñas, lo que exige usuarios con contraseña y un login.
- **Alternativas consideradas:** sesión simulada con tokens fijos en configuración (la primera versión): cumple el enunciado al pie de la letra, pero no permite probar BCrypt. Proveedor de identidad real: el enunciado no lo espera.
- **Decisión:** tabla `Users` con hash BCrypt, `POST /api/v1/sesiones` que emite un JWT HMAC-SHA256 con `role` y `route`, y validación con `JwtBearer`. Los dos endpoints del contrato no cambian.
- **Por qué:** el token sigue identificando usuario, rol y ruta, como pide el contrato, y la validación es la misma que con un proveedor real.
- **Consecuencias y trade-offs:** un tercer endpoint y una tercera entidad que el enunciado no pide.
- **Integración con la identidad corporativa:** se reemplaza el login propio por OpenID Connect con el proveedor corporativo (por ejemplo, Microsoft Entra ID). La tablet obtiene el token con Authorization Code y PKCE, y la API configura `JwtBearer` con `Authority` y `Audience` del proveedor. Los roles y la ruta llegan como claims (roles de aplicación o grupos), y se elimina la tabla `Users` y `SessionsController`. Los controladores y servicios no cambian.
- **Dónde se ve:** `API/Program.cs`, `API/Controllers/SessionsController.cs`, `Application/Services/AuthService.cs`, `Infrastructure/Services`.

### D-17 BCrypt con factor 12 y respuesta uniforme

- **Tema:** seguridad
- **Contexto:** hay que guardar contraseñas sin poder recuperarlas.
- **Alternativas consideradas:** PBKDF2 (`PasswordHasher` de ASP.NET Identity): incluido en el framework, pero no es lo que se pidió. Argon2: más resistente a GPU, pero requiere otra librería nativa.
- **Decisión:** `BCrypt.Net-Next` con `EnhancedHashPassword` (prehash SHA-384, que evita el límite de 72 bytes) y factor 12 configurable. Si el usuario no existe se verifica igual contra un hash de relleno, y el mensaje es el mismo.
- **Por qué:** unos 250 ms por intento encarecen la fuerza bruta, y no se puede saber qué usuarios existen por el tiempo de respuesta.
- **Consecuencias y trade-offs:** cada login cuesta CPU, por eso hay límite de intentos (D-18).
- **Dónde se ve:** `Infrastructure/Services/BCryptPasswordHasher.cs`, `AuthService`; pruebas `AuthServiceTests` y `BCryptPasswordHasherTests`.

### D-18 Límite de intentos de login y clave de firma obligatoria

- **Tema:** seguridad
- **Contexto:** el login es anónimo y la clave de firma protege todos los tokens.
- **Alternativas consideradas:** sin límite: expone a fuerza bruta. Bloqueo de cuenta: un atacante puede bloquear a un recolector en plena ruta.
- **Decisión:** 10 intentos por minuto por IP (configurable). La API no arranca si `Jwt:SigningKey` falta o tiene menos de 32 caracteres. Los tokens duran 12 h.
- **Por qué:** 12 h cubren el turno y los 3 h de envíos tardíos sin señal.
- **Consecuencias y trade-offs:** tablets detrás del mismo NAT comparten el límite (RIESGOS R-09). No hay tokens de renovación (R-03).
- **Dónde se ve:** `API/Program.cs`, `Infrastructure/Configuration/Options.cs`; pruebas `Too_many_login_attempts_return_429` y `The_api_refuses_to_start_without_a_signing_key`.

### D-19 Acceso por rol y por ruta

- **Tema:** seguridad
- **Contexto:** "solo el recolector registra; cada usuario consulta solo los viajes de su ruta".
- **Alternativas consideradas:** filtrar la ruta en el controlador: se puede olvidar en un endpoint nuevo.
- **Decisión:** el rol se valida con `[Authorize(Roles = "RECOLECTOR")]`; la ruta se compara con la del viaje en el servicio y, si no coincide, responde 404.
- **Por qué:** la regla de la ruta vive junto a la lógica de negocio y no revela viajes ajenos.
- **Consecuencias y trade-offs:** el coordinador recibe 403 al intentar registrar.
- **Dónde se ve:** `CollectionsController`, `CollectionService.GetTripOfUserAsync`; pruebas `AccessTests`.

### D-20 Protección de datos personales

- **Tema:** seguridad
- **Contexto:** Ley 1581 de 2012: la cédula es un dato personal y ningún dato personal puede quedar en la tablet ni en su caché.
- **Alternativas consideradas:** guardar la cédula completa en cada recolección y enmascarar al responder: multiplica el dato personal en 40.000 filas.
- **Decisión:** la cédula completa solo vive en `FarmTanks`. La recolección guarda `XXXX` más los últimos 4 dígitos. Todas las respuestas de `/api` llevan `Cache-Control: no-store`, `nosniff`, `X-Frame-Options` y una CSP estricta. Los logs no registran cédulas.
- **Por qué:** minimiza el dato y evita que el navegador lo guarde en caché.
- **Consecuencias y trade-offs:** la columna `FarmTanks.FarmerId` no está cifrada (RIESGOS R-07).
- **Dónde se ve:** `Domain/Models/FarmTank.cs`, `API/Middlewares/SecurityHeadersMiddleware.cs`; prueba `Api_responses_are_not_cached_and_never_expose_the_full_farmer_id`.

### D-21 Caché en memoria con IMemoryCache

- **Tema:** rendimiento
- **Contexto:** el catálogo de tanques y aforos se lee en cada POST, y la carga del viaje en cada GET.
- **Alternativas consideradas:** sin caché: más consultas por solicitud. Redis: necesario con varias instancias, pero agrega infraestructura que hoy no hace falta.
- **Decisión:** el catálogo completo en memoria por 10 min. Viaje y páginas del listado por 30 s, envueltos en el decorador `CachedTripRepository`, que invalida el viaje al guardar. Una lectura que coincide con una escritura no queda en caché. El tamaño de la caché está limitado (10.000 entradas).
- **Por qué:** la verificación de "cabe" siempre se hace en la base de datos, así que la caché solo afecta lo que se muestra.
- **Consecuencias y trade-offs:** con varias instancias, la carga mostrada puede atrasarse hasta 30 s, y los cambios de catálogo hasta 10 min (RIESGOS R-05 y R-06). La ganancia medida es pequeña: el cuello de botella no era la lectura.
- **Dónde se ve:** `Infrastructure/Repositories/CachedTripRepository.cs`, `CatalogRepository.cs`; pruebas `CachedTripRepositoryTests`.

### D-22 Índices: agrupado por (viaje, fecha) y llave primaria no agrupada

- **Tema:** rendimiento
- **Contexto:** el listado filtra por viaje (y opcionalmente por estado), ordena por fecha y pagina sobre más de 40.000 filas. El Id es un GUID versión 7.
- **Alternativas consideradas:** llave primaria agrupada en el GUID: SQL Server ordena los GUID por sus últimos bytes, así que la versión 7 no es secuencial para él y fragmenta la tabla.
- **Decisión:** índice agrupado `(TripId, RecordedAt, Id)`, índice `(TripId, Status, RecordedAt, Id)` para el filtro y llave primaria no agrupada.
- **Por qué:** las recolecciones de un viaje quedan contiguas y la página sale de un rango del índice.
- **Consecuencias y trade-offs:** cada inserción escribe en tres índices.
- **Dónde se ve:** `CollectionConfiguration`, `scripts/02_schema.sql`.

### D-23 Paginación por desplazamiento

- **Tema:** diseño
- **Contexto:** el contrato usa `pagina` y `tamano` (máximo 50).
- **Alternativas consideradas:** paginación por cursor: estable ante inserciones, pero no es el contrato.
- **Decisión:** `OFFSET`/`FETCH` con orden estable `RecordedAt DESC, Id DESC` y `total`.
- **Por qué:** con 55 a 70 recolecciones por viaje bastan 2 páginas.
- **Consecuencias y trade-offs:** una inserción durante la paginación puede repetir un ítem (RIESGOS R-15).
- **Dónde se ve:** `TripRepository.ListAsync`.

### D-24 Reintentos ante fallos transitorios de SQL Server

- **Tema:** operación
- **Contexto:** interbloqueos o cortes momentáneos de conexión.
- **Alternativas consideradas:** sin reintentos: el recolector vería un error 500 por un fallo pasajero.
- **Decisión:** `EnableRetryOnFailure(3)`, con la transacción del guardado dentro de la estrategia de ejecución, para que se repita completa.
- **Por qué:** con transacciones explícitas, EF Core exige ejecutar todo el bloque dentro de la estrategia.
- **Consecuencias y trade-offs:** un reintento repite el `UPDATE` y el `INSERT` completos; la idempotencia (D-10) evita duplicados.
- **Dónde se ve:** `TripRepository.SaveAsync`.

### D-25 Swagger solo en desarrollo

- **Tema:** seguridad
- **Contexto:** se pidió Swagger para explorar la API.
- **Alternativas consideradas:** publicarlo siempre: expone la superficie de la API.
- **Decisión:** el documento OpenAPI integrado de .NET 10 y Swagger UI en `/swagger`, solo en el ambiente Development. Swagger UI no funciona con la CSP estricta, así que esa política se omite solo bajo `/swagger`.
- **Por qué:** documentación interactiva sin exponerla en producción.
- **Consecuencias y trade-offs:** bajo `/swagger` no hay CSP.
- **Dónde se ve:** `API/Program.cs`; pruebas `DocumentationTests`.

### D-26 Pruebas de integración contra SQL Server real con los mismos scripts

- **Tema:** pruebas
- **Contexto:** las reglas críticas viven en la base de datos (UPDATE condicional, CHECK constraints, trigger, índice único), y los scripts deben funcionar.
- **Alternativas consideradas:** proveedor en memoria de EF Core: no ejecuta SQL real ni restricciones. SQLite: otro motor con otro comportamiento. Testcontainers: más fiel, pero requiere Docker.
- **Decisión:** una base temporal en LocalDB por ejecución, creada con los scripts 02 a 05. Cada prueba trabaja sobre su propia copia del viaje V-R07-1119. El reloj se fija en 2026-11-19 09:40 (`FakeTimeProvider`). La base se borra al terminar.
- **Por qué:** se prueba lo mismo que corre en producción, y las pruebas no se interfieren aunque corran en paralelo.
- **Consecuencias y trade-offs:** requiere LocalDB (RIESGOS R-14). Todo corre en unos 27 s.
- **Dónde se ve:** `Application.Tests/Integration/TestDatabase.cs`, `ApiFactory.cs`.

### D-27 Medición de rendimiento con un script propio

- **Tema:** pruebas
- **Contexto:** se exige al menos una medición no funcional del endpoint más exigido.
- **Alternativas consideradas:** k6 o JMeter: más completos, pero hay que instalarlos.
- **Decisión:** `performance/measure.mjs` (Node, sin dependencias), contra la API en Release y LocalDB con 40.000 recolecciones de historial y 20 concurrentes.
- **Por qué:** se ejecuta con lo que ya está instalado y reporta p50, p95 y p99 contra el objetivo.
- **Consecuencias y trade-offs:** una sola máquina con la API y la base juntas. Resultado: POST p95 de 49 a 57 ms y GET p95 de 49 a 61 ms. El p99 del POST (1,2 s) corresponde al arranque en frío.
- **Dónde se ve:** `performance/measure.mjs`, `scripts/performance/seed_performance_data.sql`.

### D-28 Código sin comentarios

- **Tema:** proceso
- **Contexto:** el equipo pidió quitar los comentarios del código.
- **Alternativas consideradas:** comentarios XML de documentación.
- **Decisión:** sin comentarios. El porqué de cada decisión vive en este documento, y los nombres en inglés describen la intención.
- **Por qué:** era una preferencia del equipo.
- **Consecuencias y trade-offs:** quien lea el código necesita este documento para entender el porqué.
- **Dónde se ve:** todo el código fuente.

## Lo que dejé fuera y por qué

- **Interfaz de la tablet (Parte 2):** se desarrolla en otro repositorio. Por eso aquí no hay revisión automática de accesibilidad ni pruebas del cliente.
- **Anulación de recolecciones:** requiere reglas de negocio que el enunciado no da (RIESGOS R-10).
- **Caché distribuida, tokens de renovación y cifrado de columnas:** no hacen falta con una sola instancia y en este alcance; quedan en RIESGOS.
- **Contenedores, CI y despliegue:** el enunciado no los espera.
- **Validar el aforo contra la báscula en línea:** no está en el alcance.

## Qué probé y qué no

- **Probé (110 pruebas):** las 5 recolecciones previas y las 7 mediciones del viaje V-R07-1119, con sus bordes (20,9 cm, 15,0 cm, 105,0 cm, 6,0 y 6,1 °C, 4,0 °C, 20 min exactos y 20 min 1 s). También validaciones, acceso por rol y ruta, idempotencia, 20 envíos concurrentes, inmutabilidad y restricciones en la base, caché, login con BCrypt y JWT, límite de intentos, documentación y dependencias entre proyectos.
- **No probé:** el comportamiento con varias instancias de la API, fallos de red reales entre la API y SQL Server, ni carga sostenida por horas.

## Si tuviera más tiempo

1. Cálculo local de la carga en el cliente para el modo sin señal (RIESGOS R-02).
2. Margen de seguridad configurable sobre la carga útil y conciliación diaria con la báscula.
3. Integración con el proveedor de identidad corporativo (D-16) y retiro de la tabla `Users`.
4. Contenedor de SQL Server para las pruebas en CI.
5. Registro de anulaciones auditado.
