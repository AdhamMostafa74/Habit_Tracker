# Design: Habit Unit & Numeric Log Progress

**Date:** 2026-12-01  
**Size:** Small change  
**Status:** Draft — awaiting approval

## Intent & Why
`Habit` already stores a numeric `DailyGoal` (e.g., `8` glasses of water, `30` minutes of walking), but `HabitLog` only tracked a categorical `Status` (`Pending`, `Completed`, `Skipped`, `Missed`) with no numeric progress or unit of measurement. Adding optional `Unit` to `Habit` and `CompletedValue` to `HabitLog` makes the API model coherent and ready for a future Android frontend without requiring client-side status calculation.

## Goals
- Allow each `Habit` to optionally specify a `Unit` (e.g., `"glasses"`, `"minutes"`, `"pages"`, or `null` for simple yes/no habits).
- Track numeric progress (`CompletedValue >= 0`) on every `HabitLog`.
- Auto-derive `HabitLogStatus` (`Completed` when `CompletedValue >= Habit.DailyGoal`, otherwise `Pending`) inside the Domain layer while respecting explicit `Skipped` / `Missed` overrides.
- Update EF Core schema (new migration applied to `HabitTrackerDb`), FluentValidation validators, API responses, and `habits.seed.json`.

## Non-Goals
- No authentication or multi-user ownership (explicitly single-user / local-first project).
- No dedicated `+1` increment/upsert endpoint yet (deferred to a future milestone if needed).
- No streak or analytics endpoints in this change.

## Constraints
- Preserve Clean Architecture boundaries (`Domain` stays dependency-free; `Application` remains HTTP-agnostic).
- Preserve existing soft-delete behavior (`IsActive` + global query filters) and unique `(HabitId, Date)` index.
- Existing seeded rows in `HabitTrackerDb` must migrate cleanly (default `CompletedValue = 0`, `Unit = NULL`).

## Approaches Considered
1. **Approach 1 (Picked) — Domain-Driven Progress on Existing Endpoints:** Add `Unit` to `Habit`, `CompletedValue` + `ApplyProgress(...)` to `HabitLog`, make `Status` optional on log create/update commands, and update existing DTOs, validators, migration, and seed JSON.
   - *Why picked:* Fixes the data model mismatch with minimal surface area and zero extra endpoints.
2. **Approach 2 — Approach 1 + Dedicated `POST /api/habits/{id}/progress` Upsert/Increment Endpoint:** Adds a new CQRS command to create-or-increment today's log by a delta.
   - *Trade-off:* Useful for a one-tap Android `+1` button later, but adds an extra vertical slice not needed yet.

## Decided Design Details
- **`Habit` (`Domain/Entities/Habit.cs`):**
  - Add `public string? Unit { get; set; }` (nullable, max length `50` in `HabitConfiguration`).
  - Trimmed on write; whitespace-only strings normalized to `null`.
- **`HabitLog` (`Domain/Entities/HabitLog.cs`):**
  - Add `public int CompletedValue { get; set; }` (non-negative, default `0` in `HabitLogConfiguration`).
  - Add domain method `ApplyProgress(int completedValue, int dailyGoal, HabitLogStatus? statusOverride)`:
    - Sets `CompletedValue = completedValue`.
    - If `statusOverride` is `HabitLogStatus.Skipped` or `HabitLogStatus.Missed`, sets `Status = statusOverride.Value`.
    - Otherwise, sets `Status = completedValue >= dailyGoal ? HabitLogStatus.Completed : HabitLogStatus.Pending`.
- **Commands, Queries & Validation (`Application`):**
  - `CreateHabit` & `UpdateHabit`: accept optional `string? Unit` (validated `<= 50` chars when provided); return `Unit` in responses (`GetHabits`, `GetAllHabits`, `GetHabitById`, `CreateHabit`, `UpdateHabit`, `RestoreHabit`).
  - `CreateHabitLog` & `UpdateHabitLog`: accept `int CompletedValue` (`>= 0`) and optional `HabitLogStatus? Status` (validated `IsInEnum()` when provided). Fetch parent `Habit.DailyGoal` and call `log.ApplyProgress(...)`.
  - Log responses (`CreateHabitLog`, `UpdateHabitLog`, `GetHabitLogs`, `GetHabitLogById`, `GetHabitById.LogSummary`): include `CompletedValue` (and `DailyGoal` / `Unit` on standalone log queries where helpful).
- **Persistence & Seeding (`Infrastructure`):**
  - EF Core migration `AddHabitUnitAndLogProgress` adding `Habits.Unit` (`nvarchar(50) NULL`) and `HabitLogs.CompletedValue` (`int NOT NULL DEFAULT 0`).
  - Update `habits.seed.json` & `HabitSeedModel` / `HabitDataSeeder` with `unit` and `completedValue`.

## Left to the Builder
- Exact wording of `[Description(...)]` OpenAPI annotations and `Habit_Tracker.Api.http` sample payloads.
- Whether `GetHabitLogs` / `GetHabitLogById` include `DailyGoal` and `Unit` alongside `CompletedValue` (proposal: include both so Android log lists can render `"6 / 8 glasses"` in one call).

