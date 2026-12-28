# luckia-prueba-tecnica-generica-net-capitole

## Decisiones de arquitectura (mini-ADR)

### ADR-01: Validación con FluentValidation y patrón `Result`

- **Contexto:** La validación ocurre en tres niveles con responsabilidades distintas: *Value Objects* en `Booking.Domain` (invariantes de dominio), validadores de comandos con FluentValidation en `Booking.Application` (forma/reglas de entrada agregando todos los errores por campo) y validación en el frontal (UX inmediata, siendo el servidor la fuente de verdad). Se opta por propagar los fallos de validación mediante el patrón `Result` en lugar de lanzar excepciones para evitar que `Executor.InvokeAsync` de Wolverine registre cada `400 Bad Request` como `Error` con *stack trace* y el payload del comando (incluyendo PII como `CustomerName` y `CustomerEmail`).
- **Decisión:**
  - Introducir `ValidationDomainError : DomainError` (con `IReadOnlyDictionary<string, string[]> Errors`) y la factoría `BookingErrors.Validation(...)`, manteniendo los demás errores de dominio sin la propiedad `Errors`.
  - Implementar `ValidationBehavior<TCommand>.ValidateAsync` devolviendo `Task<DomainError?>` para evitar lanzar excepciones, conservando `Booking.Application` libre de dependencias de Wolverine.
  - En `Booking.Infrastructure`, `ValidationBehaviorPolicy` verifica en arranque (*fail-fast*) que todo handler de `ICommand` devuelva `Result` o `Result<T>`, y `ValidationShortCircuitFrame` inserta un retorno temprano en la ejecución del comando.
  - Centralizar la serialización RFC 7807 `ProblemDetails` (incluyendo `code = "booking.validation_error"` y `errors` en *camelCase*) en `ResultExtensions.ToProblemResult`, dejando `GlobalExceptionHandler` únicamente para excepciones `500` inesperadas.
- **Alternativas consideradas:**
  - *Lanzar `ValidationException` y capturarla en `GlobalExceptionHandler`*: descartada porque contamina los logs de error con fallos de cliente y expone PII en el *payload* registrado por Wolverine.
- **Consecuencias:** Los errores de validación y de dominio fluyen de forma uniforme mediante `Result`, sin *stack traces* ni logs `Error` en respuestas `400`. Como contrapartida, los `record` de C# comparan diccionarios por referencia, por lo que los tests comprueban los campos de `ValidationDomainError` individualmente.

## Qué haría con más tiempo

### Optimización de consultas de solapamiento de periodos de tiempo en reservas confirmadas (`tstzrange` + GiST en PostgreSQL)

Para evitar el **solapamiento de periodos de tiempo (rangos de fechas `[start_at, end_at)`) entre reservas confirmadas** de un mismo recurso, actualmente:
- **Protección de concurrencia en escritura:** se garantiza de forma atómica en PostgreSQL mediante una restricción de exclusión GiST parcial (`no_overlapping_confirmed_bookings`, usando `btree_gist` y `tstzrange(start_at, end_at, '[)') WITH && WHERE (status = 'Confirmed')`), que impide confirmar dos reservas cuyos rangos de fechas se solapen para el mismo recurso.
- **Comprobación de solapamiento en lectura:** `ConfirmedOverlappingBookingSpec` comprueba si existe otra reserva confirmada con un rango de fechas solapado traduciéndose a `start_at < @end AND @start < end_at`, lo que utiliza el índice B-tree (`ix_bookings_resource_status`) en lugar del índice GiST.

A gran escala (por ejemplo, cientos de miles de reservas confirmadas para un mismo recurso), las consultas de solapamiento de rangos de fechas en reservas confirmadas y los filtros por rango (`GET /api/bookings?from=&to=`) podrían acelerarse **sin filtrar `NpgsqlRange` hacia `Booking.Domain`**:
1. Añadir una columna generada almacenada en PostgreSQL con un índice GiST:
   ```sql
   ALTER TABLE bookings
   ADD COLUMN period tstzrange
   GENERATED ALWAYS AS (tstzrange(start_at, end_at, '[)')) STORED;
   ```
2. Mapear `period` estrictamente dentro de `Booking.Infrastructure` como una *shadow property* de EF Core de tipo `NpgsqlRange<DateTimeOffset>` (manteniendo `Booking.Domain` libre de paquetes de infraestructura).
3. Consultar la *shadow property* `period` usando el operador de solapamiento `&&` de PostgreSQL desde el adaptador de consultas de lectura en `Booking.Infrastructure` (o traduciendo el predicado de solapamiento dentro de `BookingRepository`).

Referencia: [Solving the Overlap Query Problem in PostgreSQL (Redgate Simple Talk)](https://www.red-gate.com/simple-talk/databases/postgresql/solving-the-overlap-query-problem-in-postgresql/).
