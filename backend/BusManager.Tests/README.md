# BusManager.Tests — Unit Testing Guide

This project tests the core business logic of **BusManager** using **xUnit**, **SQLite In-Memory**, and **Moq**.

---

## Core Concepts (Quick Reference)

### 1. The AAA Pattern (`Arrange` → `Act` → `Assert`)
Every test in this project is organized into three clear blocks:
- **Arrange:** Set up the inputs, database rows, or mocks needed for the test.
- **Act:** Call the single method you want to test.
- **Assert:** Check that the return value and/or saved database state match what you expected.

### 2. `[Fact]` vs `[Theory]`
- **`[Fact]`** runs a test once with fixed values inside the method.
- **`[Theory]`** runs the same test multiple times, once for each `[InlineData(...)]` row (useful for testing boundary dates or invalid inputs without copy-pasting the method).

### 3. Real In-Memory Database (`TestDbFactory`) vs Mocks (`Moq`)
- **SQLite In-Memory (`Helpers/TestDbFactory.cs`):** Used when testing services that query EF Core (`TripService`, `BusDriverService`, `ServiceCalendarService`). Every test gets a brand-new SQLite database in RAM so tests never interfere with each other and do not need SQL Server running.
- **`ClearTracker()`:** EF Core caches loaded objects in memory. Calling `db.ClearTracker()` after arranging data or before reading back rows ensures queries hit the real database tables just like a fresh HTTP request.
- **Moq (`AuthServiceTests`, `TrackingHubTests`):** Used when the class depends on framework infrastructure (`UserManager<User>`, SignalR `IHubCallerClients`) that we want to simulate in memory.
  - Note: SignalR's `SendAsync(...)` is an extension method, so `TrackingHubTests` mocks the underlying `SendCoreAsync(...)` method on `IClientProxy`.

---

## Recommended Reading Order (Simplest → Advanced)

1. `Domain/ServiceCalendarTests.cs` — Pure C# logic, zero database or mocks.
2. `Common/AppTimeTests.cs` — Date/timezone conversion helpers.
3. `Services/BusDriverServiceTests.cs` — First look at `TestDbFactory` and `TestDataBuilder`.
4. `Services/TripServiceTests.cs` — Testing state rules and ownership checks.
5. `Services/ServiceCalendarServiceTests.cs` — Multi-step service logic with database assertions.
6. `Services/AuthServiceTests.cs` — Basic `Moq` setup and `Verify(..., Times.Never)`.
7. `Hubs/TrackingHubTests.cs` — Mocking SignalR caller context and capturing broadcast payloads.

---

## Running the Tests

From `/home/abady/Source/Dotnet/BusManager/backend`:

```bash
# Run all tests with readable output showing each TC-* name
dotnet test BusManager.Tests/BusManager.Tests.csproj --logger "console;verbosity=normal"

# Run a single test class
dotnet test BusManager.Tests/BusManager.Tests.csproj --filter "FullyQualifiedName~TripServiceTests"

# Run with code coverage
dotnet test BusManager.Tests/BusManager.Tests.csproj --collect:"XPlat Code Coverage"
```
