# Habit Tracker — Architecture & Design Decisions

This document explains **why** the Habit Tracker API is structured the way it is, the reasoning behind every architectural choice, how the custom MediatR-style CQRS dispatcher works under the hood, and how to extend the codebase cleanly.

---

## 1. High-Level Architecture: Clean Architecture + Vertical Slice + CQRS

The solution combines three complementary patterns so each solves a specific weakness of the others:

| Pattern | What it gives us | What problem it prevents |
| :--- | :--- | :--- |
| **Clean Architecture** (4 projects) | Strict inward dependency rule (`Api` → `Application` → `Domain` ← `Infrastructure`). | Prevents HTTP, SQL Server, or EF Core details from leaking into business logic and domain rules. |
| **Vertical Slice Architecture** (`Features/`) | Every use case (`CreateHabit`, `RestoreHabit`, `GetHabitLogs`, etc.) lives in one self-contained file. | Eliminates bloated `HabitService` / `HabitRepository` classes and stops you from jumping across 4+ layers to change a single feature. |
| **CQRS** (`Commands/` & `Queries/` + custom `Mediator`) | Explicit separation between state-changing writes (`ICommand<T>`) and read-only queries (`IQuery<T>`), dispatched through `ISender` and wrapped by `IPipelineBehavior`. | Keeps read projections fast (`AsNoTracking` + `Select`), isolates write invariants, and enables cross-cutting concerns (logging, validation, metrics, transactions) without polluting handlers. |

### Project Dependency Graph

```mermaid
flowchart LR
    Api["Habit_Tracker.Api<br/>(Endpoints, Swagger, HTTP ProblemDetails)"]
    App["Habit_Tracker.Application<br/>(CQRS Vertical Slices, Custom Mediator, Result)"]
    Infra["Habit_Tracker.Infrastructure<br/>(EF Core SQL Server, Configurations, Migrations)"]
    Domain["Habit_Tracker.Domain<br/>(Entities, Enums — Zero dependencies)"]

    Api --> App
    Api --> Infra
    Infra --> App
    Infra --> Domain
    App --> Domain
```

> **Why `Api` references `Infrastructure`:** Only as the **Composition Root** (`Program.cs` calls `builder.Services.AddInfrastructure(builder.Configuration)`). Endpoints never import `AppDbContext` or EF Core directly—they only talk to `ISender` and Application contracts.

---

## 2. Layer-by-Layer Breakdown & Thinking

### 2.1 `Habit_Tracker.Domain`
- **Contains:** `Entities/Habit.cs`, `Entities/HabitLog.cs`, `Enums/HabitLogStatus.cs`.
- **Zero NuGet packages:** No EF Core, no ASP.NET Core, no JSON attributes.
- **Design choices:**
  - `DateOnly` for `HabitLog.Date` instead of `DateTime` — a habit log represents a calendar day, not a timestamp. This avoids timezone-shift bugs between frontend and backend and maps directly to SQL Server's `date` column.
  - `HabitLogStatus` enum (`Pending`, `Completed`, `Skipped`, `Missed`) — constrains valid states at compile time; serialized as readable strings via `JsonStringEnumConverter` in `Api` and stored as `nvarchar(20)` in SQL Server.
  - `Habit.IsActive` (`bool`, default `true`) — supports soft deletion without losing historical logs.

### 2.2 `Habit_Tracker.Application`
- **Contains:**
  - `Abstractions/IAppDbContext.cs` — persistence contract exposing `DbSet<Habit>`, `DbSet<HabitLog>`, and `SaveChangesAsync`.
  - `Common/Result.cs` & `Common/Error.cs` — explicit error handling without throwing exceptions for expected business failures.
  - `Common/Mediator/` — our custom in-house MediatR-style dispatcher (explained in detail in Section 3).
  - `Common/Behaviors/LoggingBehavior.cs` — cross-cutting pipeline behavior logging request execution time and `Result` outcomes.
  - `Features/Habits/{Commands,Queries}/` and `Features/HabitLogs/{Commands,Queries}/` — self-contained vertical slices.
- **Why `IAppDbContext` instead of Generic Repositories?**
  - `DbContext` already implements **Unit of Work** and `DbSet<T>` already implements **Repository**.
  - Wrapping EF Core in a generic repository hides `.AsNoTracking()`, `.Select(...)` SQL projections, and `.IgnoreQueryFilters()`, often causing over-fetching or N+1 queries.
  - Referencing `Microsoft.EntityFrameworkCore` (abstractions/query operators only, **not** `SqlServer`) in `Application` keeps queries SQL-efficient while remaining completely independent of the database provider.
- **Why `Result` / `Result<T>` instead of returning `IResult` or throwing exceptions?**
  - Keeps `Application` 100% free of `Microsoft.AspNetCore.Http` (`IResult`, `StatusCodes`), making handlers trivially unit-testable and reusable from background jobs, gRPC, or CLI tools.
  - Expected failures (`Validation`, `NotFound`, `Conflict`) are modeled as typed `Error` values instead of exceptions, reserving exceptions strictly for truly exceptional faults.

### 2.3 `Habit_Tracker.Infrastructure`
- **Contains:**
  - `Persistence/AppDbContext.cs` — implements `IAppDbContext` and loads all `IEntityTypeConfiguration<T>` via `ApplyConfigurationsFromAssembly`.
  - `Persistence/Configurations/HabitConfiguration.cs` & `HabitLogConfiguration.cs` — Fluent API mappings kept separate from `DbContext` so it stays small.
  - `Persistence/Migrations/` — versioned SQL Server schema migrations (`InitialCreate`, `AddHabitIsActiveSoftDelete`).
  - `DependencyInjection.cs` — `AddInfrastructure(...)` registers `AppDbContext` (SQL Server) and binds `IAppDbContext` to it.
- **Key database constraints:**
  - **Unique composite index on `(HabitId, Date)`**: enforces one log per habit per day at the database level, protecting against race conditions even if two requests pass the application check simultaneously.
  - **Status stored as `nvarchar(20)`**: human-readable in SQL Server and immune to enum integer reordering.
  - **Cascade delete FK (`FK_HabitLogs_Habits_HabitId`)**: protects referential integrity if a hard delete is ever performed directly in SQL.

### 2.4 `Habit_Tracker.Api`
- **Contains:**
  - `Program.cs` — composition root, middleware pipeline, JSON enum serialization, `.NET 9 OpenAPI` (`/openapi/v1.json`) + `SwaggerUI` (`/swagger`).
  - `Endpoints/HabitsEndpoints.cs` & `HabitLogsEndpoints.cs` — thin Minimal API route groups that translate HTTP inputs into `Command`/`Query` objects, dispatch via `ISender`, and convert `Result` to HTTP responses.
  - `Common/ResultExtensions.cs` — single place that maps `Result` / `Result<T>` to `200 OK`, `201 Created`, `204 No Content`, `400 ValidationProblem`, `404 ProblemDetails`, or `409 ProblemDetails`.
  - `Common/GlobalExceptionHandler.cs` — catches malformed JSON (`BadHttpRequestException` → `400`), SQL Server constraint violations (`2601`/`2627` → `409`, `547` → `400`), and unexpected errors (`500`), returning RFC 7807 `ProblemDetails` with `traceId`.

---

## 3. How the Custom MediatR-Style Dispatcher Works

Instead of adding the external MediatR NuGet package, we implemented its exact core handling architecture in `Habit_Tracker.Application/Common/Mediator/` (~160 lines total, zero third-party dependencies).

### Core Building Blocks

| File | Role (MediatR Equivalent) |
| :--- | :--- |
| `IRequest.cs` | `IBaseRequest`, `IRequest<TResponse>`, plus CQRS markers `ICommand<TResponse>` and `IQuery<TResponse>`. |
| `IRequestHandler.cs` | `IRequestHandler<TRequest, TResponse>` with `Handle(TRequest, CancellationToken)`. |
| `IPipelineBehavior.cs` | `RequestHandlerDelegate<TResponse>` and `IPipelineBehavior<TRequest, TResponse>` for Russian-doll middleware around handlers. |
| `ISender.cs` | Entry point injected into endpoints: `Send<TResponse>(IRequest<TResponse>, CancellationToken)`. |
| `RequestHandlerWrapper.cs` | `RequestHandlerWrapper<TResponse>` & `RequestHandlerWrapperImpl<TRequest, TResponse>` — bridges runtime `request.GetType()` to strongly-typed DI resolution. |
| `Mediator.cs` | Implements `ISender` and caches one `RequestHandlerWrapperImpl` per concrete request type in a `ConcurrentDictionary<Type, object>`. |
| `MediatorServiceCollectionExtensions.cs` | `AddMediator(params Assembly[])` — registers `ISender` and scans assemblies to register every `IRequestHandler<,>` as Scoped. |

### Why `RequestHandlerWrapper<TResponse>` Exists (The Key Trick)
When an endpoint calls:
```csharp
await sender.Send(command, cancellationToken);
```
`Send<TResponse>(IRequest<TResponse> request)` only knows `TResponse` at compile time—it does **not** have `TRequest` as a generic type parameter (otherwise callers would have to write `sender.Send<CreateHabit.Command, Result<CreateHabit.Response>>(command)` everywhere).

Calling `MethodInfo.Invoke` via reflection on every request is slow and wraps exceptions in `TargetInvocationException`. Instead, just like MediatR:
1. On the **first** call for a given `TRequest`, `Mediator` constructs `RequestHandlerWrapperImpl<TRequest, TResponse>` once via `MakeGenericType` + `Activator.CreateInstance` and stores it in a static `ConcurrentDictionary<Type, object>`.
2. On **every subsequent call**, `Mediator` performs a fast dictionary lookup and calls the strongly-typed virtual method `wrapper.Handle(request, serviceProvider, cancellationToken)` — **no reflection, no `dynamic`, no `TargetInvocationException`**.

### Request & Pipeline Execution Flow

```mermaid
flowchart TD
    A["HTTP Request<br/>e.g. POST /api/habits"] --> B["Minimal API Endpoint<br/>HabitsEndpoints"]
    B --> C["ISender.Send(command)"]
    C --> D["Mediator<br/>Lookup/Cache RequestHandlerWrapperImpl&lt;TRequest, TResponse&gt;"]
    D --> E["Resolve IRequestHandler + IPipelineBehavior[] from DI"]
    E --> F["Reverse().Aggregate(...)<br/>Build nested delegate chain"]
    F --> G["LoggingBehavior (Before)<br/>Start Stopwatch & Log"]
    G --> H["CreateHabit.Handler.Handle()<br/>Validate -> EF Core -> SaveChanges"]
    H --> I["LoggingBehavior (After)<br/>Log ElapsedMs & Success/Failure"]
    I --> J["Result&lt;Response&gt; -> ResultExtensions<br/>201 Created / 400 / 404 / 409"]
```

Because `behaviors.Reverse().Aggregate(handlerDelegate, ...)` wraps from innermost to outermost, **the first behavior registered in DI executes first on the way in and last on the way out** (just like ASP.NET Core middleware and MediatR).

---

## 4. Soft Delete Design (`IsActive` + Global Query Filters)

Habits use **soft deletion** (`IsActive = false`) instead of physical row deletion so historical habit logs are never lost:

1. **Global Query Filters (EF Core):**
   - `HabitConfiguration`: `builder.HasQueryFilter(h => h.IsActive);`
   - `HabitLogConfiguration`: `builder.HasQueryFilter(l => l.Habit.IsActive);`
   - **Why both?** Matching filters ensure logs of soft-deleted habits are automatically hidden from active queries *and* prevent EF Core's `PossibleIncorrectRequiredNavigationWithQueryFilterInteraction` warning on the required `HabitLog -> Habit` navigation.
2. **Endpoint behavior with soft delete:**
   - `GET /api/habits` — returns **active** habits only (uses global filter).
   - `GET /api/habits/all` — uses `.IgnoreQueryFilters()` to return **both active and inactive** habits with their `isActive` status.
   - `DELETE /api/habits/{id}` — sets `habit.IsActive = false` (`204 No Content`).
   - `PUT /api/habits/{id}` — uses `.IgnoreQueryFilters()` to distinguish between a non-existent habit (`404 Not Found`) and a disabled habit (`409 Conflict`: *"Habit is disabled and cannot be edited. Restore it first."*).
   - `POST /api/habits/{id}/restore` — uses `.IgnoreQueryFilters()` to set `IsActive = true` (`404` if missing, `409` if already active, `200 OK` on restore).

---

## 5. Error Handling Strategy

Every error across the API returns a uniform **RFC 7807 `ProblemDetails`** payload with `traceId`:

| Scenario | Where handled | HTTP Status |
| :--- | :--- | :--- |
| Input validation failure | Slice `Handler` → `Error.Validation(...)` → `ResultExtensions` | `400 Bad Request` (`ValidationProblemDetails`) |
| Missing entity | Slice `Handler` → `Error.NotFound(...)` → `ResultExtensions` | `404 Not Found` |
| Duplicate `(HabitId, Date)`, editing inactive habit, restoring active habit | Slice `Handler` → `Error.Conflict(...)` → `ResultExtensions` | `409 Conflict` |
| Malformed JSON / invalid enum / invalid `DateOnly` | `GlobalExceptionHandler` (`BadHttpRequestException`) | `400 Bad Request` |
| Concurrent unique index race (`SQL 2601/2627`) | `GlobalExceptionHandler` (`DbUpdateException`) | `409 Conflict` |
| Foreign key violation (`SQL 547`) | `GlobalExceptionHandler` (`DbUpdateException`) | `400 Bad Request` |
| Unexpected crash | `GlobalExceptionHandler` (details only in `Development`) | `500 Internal Server Error` |

---

## 6. How to Extend This Project

### Adding a New CQRS Feature (e.g., `GetHabitStreak`)
1. Create `Habit_Tracker.Application/Features/Habits/Queries/GetHabitStreak.cs` with `Query : IQuery<Result<Response>>`, `Response`, and `Handler : IRequestHandler<Query, Result<Response>>`.
   - **No DI registration needed** — `AddMediator(...)` automatically discovers and registers it via assembly scanning.
2. Map the route in `Habit_Tracker.Api/Endpoints/HabitsEndpoints.cs` calling `await sender.Send(new GetHabitStreak.Query(id), ct)`.

### Adding a New Pipeline Behavior (e.g., Validation or Performance Warning)
1. Create a class in `Habit_Tracker.Application/Common/Behaviors/` implementing `IPipelineBehavior<TRequest, TResponse>`.
2. Register it in `Habit_Tracker.Application/DependencyInjection.cs`:
   ```csharp
   services.AddScoped(typeof(IPipelineBehavior<,>), typeof(YourNewBehavior<,>));
   ```

### Adding & Applying Database Migrations
```powershell
dotnet ef migrations add <MigrationName> --project Habit_Tracker.Infrastructure --startup-project Habit_Tracker.Api --output-dir Persistence/Migrations
dotnet ef database update --project Habit_Tracker.Infrastructure --startup-project Habit_Tracker.Api
```

### Running the API
```powershell
dotnet run --project Habit_Tracker.Api/Habit_Tracker.Api.csproj
```
Then open `http://localhost:5026/swagger` or execute the requests in `Habit_Tracker.Api/Habit_Tracker.Api.http`.

