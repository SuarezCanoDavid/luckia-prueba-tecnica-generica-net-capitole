# luckia-prueba-tecnica-generica-net-capitole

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
