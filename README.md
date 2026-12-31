# luckia-prueba-tecnica-generica-net-capitole

## Cómo ejecutar

1. Copia el fichero de entorno en la raíz (si aún no existe):
   ```powershell
   Copy-Item .env.example .env
   ```
2. Levanta toda la solución (PostgreSQL, RabbitMQ, migraciones, API, Worker, Frontend y Aspire Dashboard):
   ```powershell
   docker compose up --build
   ```
   > **Datos semilla:** No se cargan reservas iniciales automáticamente; la base de datos arranca limpia tras ejecutar las migraciones con `Booking.Migrator`. Puedes crear reservas desde el frontal (`/bookings/new`) o vía `POST /api/bookings`.

### Ejecutar los tests

- **Backend (.NET):** *(requiere Docker Desktop en ejecución para los tests de integración con Testcontainers)*
  ```powershell
  dotnet test backend/Booking.slnx
  ```
- **Frontend (React + Vitest):**
  ```powershell
  cd frontend
  npm run build && npm run lint && npx vitest run
  ```

## URLs útiles (Docker Compose)

| Servicio | URL |
| :--- | :--- |
| Frontend (React + Vite) | http://localhost:5173 (local y Docker Compose, según `FRONTEND_PORT`) |
| API REST | http://localhost:8080/api/bookings |
| Documentación OpenAPI (Scalar) | http://localhost:8080/scalar |
| OpenAPI JSON | http://localhost:8080/openapi/v1.json |
| Health check (PostgreSQL + RabbitMQ) | http://localhost:8080/health |
| RabbitMQ Management (`bookings` / `bookings`) | http://localhost:15672 |
| Aspire Dashboard (logs y trazas OTel) | http://localhost:18888 |

## Diagramas

### Arquitectura general

```mermaid
flowchart LR
    Web["Frontend (React + Vite)"] -->|"REST + X-Correlation-Id"| Api["Booking.Api"]
    Api --> App["Booking.Application (CQRS + Validation)"]
    App --> Domain["Booking.Domain (Aggregate + VOs + Specs)"]
    Api --> Infra["Booking.Infrastructure (EF Core + Wolverine)"]
    Infra --> Pg["PostgreSQL"]
    Infra -->|"Transactional Outbox"| Rmq["RabbitMQ"]
    Rmq --> Worker["Booking.Notifications.Worker"]
    Worker --> Pg
    Api -.->|"OTel"| Aspire["Aspire Dashboard"]
    Worker -.->|"OTel"| Aspire
```

### Flujo de eventos al confirmar una reserva

```mermaid
sequenceDiagram
    actor User as Usuario
    participant Web as Frontend
    participant Api as Booking.Api
    participant App as ConfirmBookingHandler
    participant DB as PostgreSQL (bookings + wolverine)
    participant Broker as RabbitMQ (booking.events)
    participant Worker as Notifications.Worker

    User->>Web: Click "Confirmar reserva"
    Web->>Api: POST /api/bookings/{id}/confirm
    Api->>App: Invoke ConfirmBookingCommand
    App->>DB: Carga agregado y comprueba solape (ConfirmedOverlappingBookingSpec)
    App->>App: Booking.Confirm() registra BookingConfirmed
    App->>DB: UnitOfWork (commit único: estado Confirmed + Outbox BookingConfirmedV1)
    Api-->>Web: 200 OK (BookingDto)
    DB-->>Broker: Publicador Outbox envía booking.confirmed.v1
    Broker-->>Worker: Entrega desde cola booking.notifications
    Worker->>DB: INSERT idempotente por EventId en esquema notifications
```

## Topología de RabbitMQ

| Elemento | Nombre | Detalle |
| :--- | :--- | :--- |
| Exchange | `booking.events` | Tipo `topic` |
| Routing key (confirmación) | `booking.confirmed.v1` | Enlazada a `booking.notifications` (`BookingConfirmedV1`) |
| Routing key (cancelación) | `booking.cancelled.v1` | Enlazada a `booking.notifications` (`BookingCancelledV1`) |
| Cola principal | `booking.notifications` | Consumida por `Booking.Notifications.Worker` |
| Cola de errores (DLQ) | `booking.notifications.dlq` | Configurada como *Dead Letter Queue* de `booking.notifications` |

- **Política de reintentos (Worker):** ante cualquier excepción se reintenta con *cooldown* de `50 ms`, `100 ms` y `250 ms`; si el fallo persiste, el mensaje se mueve a la cola de error / DLQ.
- **Idempotencia:** la tabla del esquema `notifications` aplica unicidad sobre `EventId`, descartando duplicados sin provocar error.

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

### ADR-02: Elección del mediator (Wolverine)

- **Contexto:** La arquitectura CQRS requiere un *mediator* para desacoplar los endpoints de los casos de uso, soportar *pipeline behaviors* (`LoggingBehavior`, `ValidationBehavior`) y convivir con la mensajería asíncrona y el patrón *Transactional Outbox*.
- **Decisión:** Utilizar **Wolverine** (`WolverineFx`) como *mediator* y bus de mensajes, manteniendo `Booking.Application` libre de dependencias directas mediante *policies* en `Booking.Infrastructure`.
- **Alternativas consideradas:**
  - *MediatR*: descartada por su cambio de licencia comercial (frente a la licencia MIT de Wolverine).
  - *Mediator (source generator)* o *implementación propia*: descartadas porque no aportan integración nativa con *Transactional Outbox* y RabbitMQ, lo que obligaría a combinar y mantener librerías adicionales.
- **Consecuencias:** Licencia MIT, generación de código en compilación/arranque sin reflexión en tiempo de ejecución y un único modelo consistente para comandos, queries, eventos y *Outbox*. Como contrapartida, tiene una curva de aprendizaje ligeramente mayor para personalizar *middleware* mediante *frames* de JasperFx.

### ADR-03: Modelado del solape y estrategia de concurrencia

- **Contexto:** No pueden existir dos reservas `Confirmed` solapadas para el mismo `ResourceId` (intervalos semiabiertos `[Start, End)` en `DateRange`, comprobados en BD con `ConfirmedOverlappingBookingSpec`), mientras que las `Pending` sí pueden solaparse. Además, dos confirmaciones simultáneas sobre rangos solapados no pueden terminar ambas en `Confirmed` (*race condition* en *check-then-act*).
- **Decisión:** Garantizar la exclusión de forma atómica en PostgreSQL mediante una restricción de exclusión GiST parcial (`no_overlapping_confirmed_bookings`, con `btree_gist` y `tstzrange(start_at, end_at, '[)') WITH && WHERE (status = 'Confirmed')`), traduciendo la violación de restricción al error de dominio `booking.overlap` (`409 Conflict`).
- **Alternativas consideradas:**
  - *Concurrencia optimista (`xmin` / `RowVersion`)*: descartada porque no detecta inserciones/confirmaciones concurrentes sobre filas distintas del mismo recurso.
- **Consecuencias:** Integridad garantizada a nivel de motor incluso con múltiples instancias de la API y sin bloqueos manuales en aplicación. Como contrapartida, la solución se apoya en una capacidad específica de PostgreSQL (`btree_gist` + `EXCLUDE USING gist`).

### ADR-04: Outbox, broker e idempotencia del consumidor

- **Contexto:** Al confirmar o cancelar una reserva es necesario publicar `BookingConfirmedV1` / `BookingCancelledV1` en RabbitMQ de forma fiable, evitando la doble escritura (si el broker cae tras el commit en BD el evento no puede perderse) y tolerando entregas duplicadas (*at-least-once*) en `Booking.Notifications.Worker`. Además, los fallos persistentes en el consumidor no deben bloquear la cola indefinidamente.
- **Decisión:**
  - **Transactional Outbox (Wolverine + PostgreSQL):** Persistir los eventos de integración (`BookingConfirmedV1`, `BookingCancelledV1`) en la misma transacción de base de datos que el cambio del agregado; un proceso en segundo plano los publica en RabbitMQ y reintenta ante fallos.
  - **Broker RabbitMQ:** Publicar en un exchange de tipo `topic` (`booking.events`) hacia la cola `booking.notifications`, con `booking.notifications.dlq` como cola de mensajes fallidos (DLQ).
  - **Resiliencia e idempotencia en el consumidor:** Configurar reintentos con espera incremental antes de enviar a la DLQ, y garantizar la deduplicación de forma atómica en base de datos mediante una restricción única por `EventId`.
- **Alternativas consideradas:**
  - *Publicar directamente en RabbitMQ dentro del handler*: descartada por riesgo de doble escritura (inconsistencia entre PostgreSQL y RabbitMQ si el broker cae o falla la transacción).
  - *Implementar una tabla `OutboxMessages` y un `BackgroundService` propios*: descartada porque Wolverine ya provee *Transactional Outbox* durable sobre PostgreSQL integrado con EF Core y RabbitMQ.
  - *Comprobar existencia previa (`SELECT` antes de `INSERT`) en el Worker*: descartada porque es vulnerable a *race conditions* con entregas concurrentes; la restricción única en BD es atómica.
- **Consecuencias:** Confirmar/cancelar sigue devolviendo `200` aunque RabbitMQ esté caído (el evento queda en el esquema `wolverine` y se publica cuando el broker vuelve), no hay notificaciones duplicadas ante reentregas y los mensajes venenosos terminan en `booking.notifications.dlq`. Como contrapartida, existe consistencia eventual entre la confirmación y el registro de la notificación.

### ADR-05: Diseño de `GenericTable<T>` en React

- **Contexto:** La prueba solicita una tabla reutilizable y genérica (`GenericTable<T>`) desacoplada del dominio de reservas, con activación por teclado (`Enter`), estados de carga y vacío, y tests propios.
- **Decisión:** Implementar `GenericTable<T>` en `frontend/src/components/GenericTable.tsx` usando *props* tipadas con genéricos de TypeScript (`items`, `header`, `renderRow`, `onRowClick`, `getRowKey`, `emptyText`, `loading`), descomponiendo el `<tbody>` en subcomponentes internos (`LoadingRow`, `EmptyRow`, `DataRow`, `TableBody`) con retornos tempranos. Cuando se proporciona `onRowClick`, cada fila recibe `tabIndex={0}`, `onClick` y `onKeyDown` (tecla `Enter`).
- **Alternativas consideradas:**
  - *Librería de data-grid de terceros (TanStack Table, AG Grid, etc.)*: descartada porque los requisitos piden un componente propio reutilizable y el caso de uso no necesita virtualización ni edición en línea.
  - *Definir columnas mediante un array de configuración (`ColumnDef<T>[]`)*: descartada frente a `header` + `renderRow` porque esta última es más flexible en React, se alinea directamente con la firma sugerida en el enunciado y evita indirecciones innecesarias.
- **Consecuencias:** Cero conocimiento del dominio de reservas, accesibilidad básica por teclado, renderizado fácil de leer sin ternarios anidados y tests unitarios sencillos (`GenericTable.test.tsx`). Como contrapartida, el consumidor controla el número de columnas (`header` y `renderRow` deben mantenerse sincronizados).

## Frontal (`frontend/`)

- **Variante elegida:** **React 19 + TypeScript (modo `strict`) + Vite**, elegido por su simplicidad de configuración, ecosistema maduro para formularios/datos y buena integración con Vitest + Testing Library.
- **Stack:** React Router (rutas `/bookings`, `/bookings/new`, `/bookings/:id`), TanStack Query v5 (`useQuery` / `useMutation`), React Hook Form + Zod v4, CSS plano en `src/index.css` y Vitest + Testing Library.
- **Ejecución local (solo frontal, backend en Docker):**
  ```powershell
  docker compose up --build booking.api booking.notifications.worker
  cd frontend
  npm run dev
  ```
- **Validación y tests del frontal:**
  ```powershell
  cd frontend
  npm run build && npm run lint && npx vitest run
  ```
- **Estructura de carpetas:**
  ```text
  frontend/src/
  ├── api/                  # Cliente HTTP (fetch + X-Correlation-Id), DTOs, bookingsApi y errors (ProblemDetails)
  ├── components/           # Componentes genéricos reutilizables (GenericTable, Pagination, StatusBadge, ErrorBanner, FormField)
  ├── pages/
  │   ├── BookingsListPage/     # Listado, filtros, toolbar, tabla, hook useBookingsListParams y tests
  │   ├── CreateBookingPage/    # Formulario de alta, schema Zod, página y tests
  │   └── BookingDetailsPage/   # Detalle, acciones confirmar/cancelar, página y tests
  ├── utils/                # Utilidades puras (dateTime.ts, numbers.ts)
  └── App.tsx               # QueryClientProvider, BrowserRouter y rutas
  ```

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

### Despacho selectivo de eventos de dominio sin handlers

Actualmente `UnitOfWork` despacha todos los eventos de dominio mediante `IMessageBus.InvokeAsync`, lo que exige que exista un handler registrado para cada evento (por ejemplo, `BookingCreatedHandler` únicamente para registrar un log). Con más tiempo, se podría comprobar si Wolverine tiene un handler registrado para el tipo del evento antes de invocarlo (o encapsularlo en un `IDomainEventDispatcher`), evitando crear handlers vacíos para eventos de dominio sin consumidores y manteniendo la ejecución síncrona dentro del mismo scope/transacción.

## Declaración de uso de herramientas de IA

Se utilizó **Antigravity** (con modelos **Gemini**) como asistente durante el desarrollo para acelerar tareas iterativas: scaffolding de proyectos y componentes, generación de borradores de tests unitarios, refactorizaciones puntuales de estilo y redacción inicial de documentación/ADRs. Todas las decisiones de arquitectura, reglas de dominio, contratos de API y cambios en código fueron revisados y validados manualmente.
