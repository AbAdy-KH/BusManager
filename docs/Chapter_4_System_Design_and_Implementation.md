# Chapter 4: System Design and Implementation

## 4.1 Introduction

This chapter describes how the **BusManager** system was designed and built. Chapter 3 defined *what* the system must do (the functional and non-functional requirements). This chapter explains *how* those requirements were turned into a working system.

The chapter covers:

- **System architecture (4.2):** the layered Clean Architecture on the backend, the React single-page application on the frontend, and how they communicate over REST and WebSockets.
- **System design (4.3):** the main modules, the relational database schema, the class structure of the domain model, and sequence diagrams for the most important interactions.
- **User interface design (4.4):** the layout and design principles of the Administrator Dashboard and the Driver Portal, including bilingual (Arabic/English) support.
- **System implementation (4.5):** the development environment, how each main module was implemented, and the algorithms used (calendar-based trip generation, timezone handling, nearest-stop detection, GPS throttling, and the trip status state machine).
- **Screenshots (4.6):** the main screens of the finished system.

---

## 4.2 System Architecture

BusManager follows a **client–server architecture** made of three main parts:

1. **Frontend client:** a React single-page application (SPA) that runs in the browser. Administrators use it on desktop; drivers use it on a smartphone or tablet.
2. **Backend server:** an ASP.NET Core Web API organized according to **Clean Architecture**. It exposes a REST API and a real-time SignalR hub.
3. **Database:** a Microsoft SQL Server relational database accessed through Entity Framework Core.

Two external services are also used: **CartoDB Voyager** for map tiles and the public **OSRM** routing service for drawing street-following route lines.

### 4.2.1 High-Level Architecture

```mermaid
flowchart LR
    subgraph Clients["Clients (Web Browser)"]
        A["Administrator Dashboard (Desktop)"]
        D["Driver Portal (Smartphone / Tablet)"]
    end

    subgraph Server["Backend: ASP.NET Core Web API"]
        API["REST Controllers (JWT + RBAC)"]
        HUB["SignalR TrackingHub (WebSockets)"]
        APP["Application Layer (Services, DTOs, AppTime)"]
        INF["Infrastructure Layer (EF Core, Repositories, UnitOfWork)"]
    end

    DB[("Microsoft SQL Server")]
    TILES["CartoDB Map Tiles"]
    OSRM["OSRM Routing API"]

    A -- "HTTPS / JSON" --> API
    D -- "HTTPS / JSON" --> API
    D -- "GPS coordinates (WebSocket)" --> HUB
    HUB -- "Live bus locations (WebSocket)" --> A
    API --> APP
    HUB --> APP
    APP --> INF
    INF --> DB
    A -. "map tiles" .-> TILES
    D -. "map tiles" .-> TILES
    A -. "route geometry" .-> OSRM
    D -. "route geometry" .-> OSRM
```

**Figure 4.1:** High-level architecture of BusManager.

Communication between the client and the server uses two channels:

| Channel | Technology | Used for |
|---|---|---|
| **REST API** | HTTPS + JSON, JWT Bearer tokens | All create/read/update/delete operations, login, token refresh, trip actions (start, cancel start, end), and trip generation. |
| **Real-time channel** | ASP.NET Core SignalR over WebSockets | Streaming the driver's GPS position to the server and broadcasting live bus locations to all connected administrators. |

### 4.2.2 Backend: Clean Architecture

The backend is divided into four projects. Each layer depends only on the layers inside it, so the business rules in the center do not depend on the database, the web framework, or any external service.

```mermaid
flowchart TB
    API["BusManager.Api - Presentation Layer (Controllers, SignalR Hub, Program.cs)"]
    INF["BusManager.Infrastructure (ApplicationDbContext, Repositories, UnitOfWork, Migrations, DatabaseSeeder)"]
    APP["BusManager.Application (Services, DTOs, AppTime, Repository Interfaces)"]
    DOM["BusManager.Domain (Entities and Enums)"]

    API --> APP
    API --> INF
    INF --> APP
    APP --> DOM
    INF --> DOM
```

**Figure 4.2:** Dependency direction between the backend layers.

| Layer | Project | Responsibility |
|---|---|---|
| **Domain** | `BusManager.Domain` | Core business entities (`User`, `Driver`, `Bus`, `BusDriver`, `StopPoint`, `Route`, `RouteStop`, `Trip`, `ServiceCalendar`, `CalendarTripTemplate`) and enums (`UserRole`, `TripStatus`, `TripDirection`). It contains no database or web code. |
| **Application** | `BusManager.Application` | Business logic in services (`TripService`, `BusDriverService`, `ServiceCalendarService`, `AuthService`, ...), Data Transfer Objects (DTOs), repository and Unit of Work interfaces, and the `AppTime` timezone helper. |
| **Infrastructure** | `BusManager.Infrastructure` | Data access: `ApplicationDbContext` (EF Core), the generic `Repository<T>`, specific repositories, `UnitOfWork`, EF Core migrations, UTC value converters, and the development `DatabaseSeeder`. |
| **Presentation (API)** | `BusManager.Api` | HTTP controllers, the SignalR `TrackingHub`, JWT authentication setup, CORS, rate limiting, Swagger UI, and dependency injection configuration in `Program.cs`. |

A fifth project, `BusManager.Tests`, contains the automated unit tests (xUnit). It is described in Chapter 5.

**Main design patterns used on the backend:**

- **Repository pattern and Unit of Work:** every entity has a repository (`IBusRepository`, `ITripRepository`, ...) built on a generic `Repository<T>`. The `IUnitOfWork` groups all repositories and saves changes in a single transaction.
- **Dependency Injection:** services and repositories are registered in the ASP.NET Core container and injected through constructors. This keeps classes loosely coupled and makes them easy to test.
- **DTO pattern:** controllers receive and return DTOs (for example `TripDto`, `TripListDto`, `BusLocationDto`) instead of database entities. This hides internal fields and prevents JSON serialization cycles.
- **Result object:** trip actions return a `TripActionResult` (`Success`, `NotFound`, `Forbidden`, `InvalidState`), which the controller maps to the correct HTTP status code (`200`, `404`, `403`, `400`).

### 4.2.3 Frontend Architecture

The frontend is a React 19 single-page application built with Vite. Its code is organized by responsibility so that UI components stay small and simple:

```mermaid
flowchart TB
    PAGES["Pages (LoginPage, AdminPage, BusDriverPage, DriverPage, NotFoundPage)"]
    COMP["Components (admin, driver, myMap, common, layout)"]
    HOOKS["Custom Hooks (useAdminPage, useDriverPage, useDriverLocationSender, useCrudTab, forms)"]
    SERV["Services (apiClient, authService, tripService, busService, calendarService, trackingHubService)"]
    CTX["Context (AuthContext, LanguageContext)"]
    BACK["Backend REST API + SignalR Hub"]

    PAGES --> COMP
    PAGES --> HOOKS
    COMP --> HOOKS
    HOOKS --> SERV
    HOOKS --> CTX
    SERV --> BACK
```

**Figure 4.3:** Frontend layers.

| Folder | Responsibility |
|---|---|
| `pages/` | One component per screen. Pages are thin: they call a page hook and pass data to components. |
| `components/` | Reusable UI, grouped by domain: `admin/buses`, `admin/drivers`, `admin/trips`, `admin/calendars`, `admin/stops`, `admin/routes`, `admin/routeStops`, `driver/`, `myMap/` (maps), `common/` (shared tables, buttons, filter bars), and `layout/`. |
| `hooks/` | All state and logic: data loading, form handling (`hooks/forms/*`), live tracking, map behavior (`useDriverRouteMap`, `useFleetMap`, `useLocationPickerMap`), and generic helpers (`useCrudTab`, `useTableSearch`, `useGroupedTrips`). |
| `services/` | All HTTP and SignalR calls. `apiClient.js` attaches the JWT token and automatically refreshes it when it expires. Each domain has its own service file. |
| `context/` | Global state: `AuthContext` (current user and roles) and `LanguageContext` (Arabic/English and RTL/LTR). |
| `config/api.config.js` | One central list of every backend route and the SignalR hub URL. |
| `locales/` | Translation dictionaries `en.js` and `ar.js`. |

---

## 4.3 System Design

### 4.3.1 System Components / Modules

The system is divided into seven functional modules:

| # | Module | Main users | Description |
|---|---|---|---|
| 1 | **Authentication & Authorization** | All | Login with email and password, JWT access tokens (5-minute lifetime), rotating refresh tokens (7-day lifetime, stored as BCrypt hashes), logout, login rate limiting (5 attempts per minute per IP), and role-based access (`Admin`, `Driver`). Only an Admin can register new accounts. |
| 2 | **Fleet & Personnel Management** | Admin | Create, view, edit and delete buses (number, plate, capacity, active status) and drivers (name, email, phone, license number). |
| 3 | **Stop & Route Management** | Admin | Create stop points by clicking on an interactive map, create routes, and attach stops to a route in a fixed order (`RouteStop`) with estimated minutes from the start. A popup map shows the full route and its numbered stops. |
| 4 | **Attendance & Bus Assignment** | Admin | Assign a bus to a driver for a specific day (`BusDriver`). This daily assignment links the driver to the bus for trips and live tracking. |
| 5 | **Trip & Service Calendar Management** | Admin | Create trips manually, or define a **service calendar** (date range + operating weekdays) with **trip templates** (route, bus, driver, departure and arrival time). The system then generates all trips for a selected day automatically. Trips are grouped by status: Scheduled, In Progress, Completed. |
| 6 | **Real-Time Tracking** | Driver → Admin | The Driver Portal reads the device GPS and sends it to the SignalR hub. The server checks the driver's assignment for today, attaches the real bus information, and broadcasts it to all administrators, who see the bus moving on the Live Fleet Map. |
| 7 | **Driver Portal** | Driver | Shows the driver's assigned bus and today's trips, lets the driver start, cancel the start of, or end a trip, and shows a live route map with ordered stops, the street-following route line, and the nearest stop. |

### 4.3.2 Database Design

The database is a relational SQL Server database created with EF Core **code-first migrations**. ASP.NET Core Identity provides the user and role tables, which were renamed to `Users`, `Roles` and `UserRoles`.

#### Entity–Relationship Diagram

```mermaid
erDiagram
    USERS ||--o{ USER_ROLES : has
    ROLES ||--o{ USER_ROLES : has
    USERS ||--o{ BUSES_DRIVERS : "drives (as Driver)"
    BUSES ||--o{ BUSES_DRIVERS : "assigned in"
    BUSES_DRIVERS ||--o{ TRIPS : "operates"
    ROUTES ||--o{ TRIPS : "followed by"
    SERVICE_CALENDARS ||--o{ TRIPS : "generates"
    ROUTES ||--o{ ROUTE_STOPS : contains
    STOP_POINTS ||--o{ ROUTE_STOPS : "appears in"
    SERVICE_CALENDARS ||--o{ CALENDAR_TRIP_TEMPLATES : defines
    ROUTES ||--o{ CALENDAR_TRIP_TEMPLATES : "used by"
    BUSES ||--o{ CALENDAR_TRIP_TEMPLATES : "used by"
    USERS ||--o{ CALENDAR_TRIP_TEMPLATES : "assigned driver"

    USERS {
        string Id PK
        string Name
        string Email
        string PhoneNumber
        string PasswordHash
        string Discriminator "User or Driver"
        string LicenseNumber "Driver only"
        string RefreshTokenHash
        datetime RefreshTokenExpiresAt
        datetime RefreshTokenRevokedAt
    }
    ROLES {
        string Id PK
        string Name "Admin, Driver, Student"
    }
    USER_ROLES {
        string UserId PK, FK
        string RoleId PK, FK
    }
    BUSES {
        string Id PK
        int Number
        string PlateNumber
        int Capacity
        bool IsActive
    }
    BUSES_DRIVERS {
        string Id PK
        string BusId FK
        string DriverId FK
        datetime CreatedAt "UTC, defines the assignment day"
    }
    STOP_POINTS {
        string Id PK
        string Name
        string Address
        decimal Latitude "precision 9,6"
        decimal Longitude "precision 9,6"
        bool IsDropPoint
        bool IsActive
    }
    ROUTES {
        string Id PK
        string Name
        string Code
    }
    ROUTE_STOPS {
        string RouteId PK, FK
        string StopPointId PK, FK
        int SequenceOrder
        int EstimatedMinutesFromStart
    }
    TRIPS {
        string Id PK
        string BusDriverId FK
        string RouteId FK
        string ServiceCalendarId FK
        int Status "0 Scheduled, 1 InProgress, 2 Completed, 3 Cancelled"
        int Direction "0 Outbound, 1 Inbound"
        datetime ScheduledStartTime "UTC"
        datetime ScheduledArrivalTime "UTC"
        datetime ActualStartTime "UTC"
        datetime ActualArrivalTime "UTC"
        string Notes
    }
    SERVICE_CALENDARS {
        string Id PK
        string Name
        date StartDate
        date EndDate
        bool Sunday
        bool Monday
        bool Tuesday
        bool Wednesday
        bool Thursday
        bool Friday
        bool Saturday
        bool IsActive
    }
    CALENDAR_TRIP_TEMPLATES {
        string Id PK
        string ServiceCalendarId FK
        string RouteId FK
        string BusId FK
        string DriverId FK
        time DepartureTime "local Jordan time"
        time ArrivalTime "local Jordan time"
        int Direction
        string Notes
        bool IsActive
    }
```

**Figure 4.4:** Entity–Relationship Diagram of the BusManager database.

#### Table Descriptions

| Table | Purpose | Key design decisions |
|---|---|---|
| `Users` | Stores all user accounts (administrators and drivers). | Uses ASP.NET Core Identity. `Driver` inherits from `User` (Table-Per-Hierarchy), so drivers are stored in the same table with an extra `LicenseNumber` column and a `Discriminator` column. Refresh tokens are stored only as BCrypt hashes. |
| `Roles`, `UserRoles` | Role-based access control. | Roles are `Admin`, `Driver` and `Student` (Student is reserved for future work). |
| `Buses` | Fleet vehicles. | `IsActive` allows hiding a bus without deleting it. |
| `BusesDrivers` | Daily driver–bus assignment (attendance). | `CreatedAt` (UTC) decides which operational day the assignment belongs to. Trips reference this table, so a trip always knows both its driver and its bus. |
| `StopPoints` | Pickup and drop-off locations. | Coordinates are stored as `decimal(9,6)` (about 0.1 m precision). `IsDropPoint` separates drop-off and pickup points on the map. |
| `Routes` | Named bus lines (for example "University – City Center"). | Has a short `Code` for quick identification. |
| `RouteStops` | Ordered stops of each route (many-to-many between `Routes` and `StopPoints`). | Composite primary key `(RouteId, StopPointId)`. `SequenceOrder` defines the order; `EstimatedMinutesFromStart` supports arrival estimates. |
| `Trips` | One bus journey along a route at a specific time. | All four timestamps are stored in **UTC**. `ServiceCalendarId` is set when the trip was generated from a calendar (set to `NULL` if the calendar is deleted). |
| `ServiceCalendars` | Recurring schedule period (for example a semester). | Inspired by the GTFS `calendar.txt` standard: a date range plus seven weekday flags. `StartDate`/`EndDate` are date-only values. |
| `CalendarTripTemplates` | Reusable daily trip pattern inside a calendar. | Times are stored as local wall-clock `TimeSpan` values (for example 08:00) and converted to UTC when trips are generated. Deleted together with their calendar (cascade delete). |

**Timestamp policy:** every point in time (`Trips` timestamps, `BusesDrivers.CreatedAt`, refresh-token dates) is stored in UTC. EF Core value converters mark these values as `DateTimeKind.Utc` when they are read, so the API always returns ISO-8601 strings ending with `Z`, and the browser converts them to local time correctly.

### 4.3.3 Class Diagram

Figure 4.5 shows the domain entities and their relationships. Figure 4.6 shows the main service classes and how they depend on the repository abstractions.

```mermaid
classDiagram
    class IdentityUser {
        +string Id
        +string Email
        +string UserName
        +string PhoneNumber
        +string PasswordHash
    }
    class User {
        +string Name
        +string RefreshTokenHash
        +DateTime RefreshTokenExpiresAt
        +DateTime RefreshTokenRevokedAt
    }
    class Driver {
        +string LicenseNumber
    }
    class Bus {
        +string Id
        +int Number
        +string PlateNumber
        +int Capacity
        +bool IsActive
    }
    class BusDriver {
        +string Id
        +string BusId
        +string DriverId
        +DateTime CreatedAt
    }
    class StopPoint {
        +string Id
        +string Name
        +string Address
        +decimal Latitude
        +decimal Longitude
        +bool IsDropPoint
        +bool IsActive
    }
    class Route {
        +string Id
        +string Name
        +string Code
        +ICollection~RouteStop~ RouteStops
    }
    class RouteStop {
        +string RouteId
        +string StopPointId
        +int SequenceOrder
        +int EstimatedMinutesFromStart
    }
    class Trip {
        +string Id
        +string BusDriverId
        +string RouteId
        +string ServiceCalendarId
        +TripStatus Status
        +TripDirection Direction
        +DateTime ScheduledStartTime
        +DateTime ScheduledArrivalTime
        +DateTime ActualStartTime
        +DateTime ActualArrivalTime
        +string Notes
    }
    class ServiceCalendar {
        +string Id
        +string Name
        +DateTime StartDate
        +DateTime EndDate
        +bool Sunday
        +bool Monday
        +bool Tuesday
        +bool Wednesday
        +bool Thursday
        +bool Friday
        +bool Saturday
        +bool IsActive
        +RunsOnDate(DateTime date) bool
    }
    class CalendarTripTemplate {
        +string Id
        +string ServiceCalendarId
        +string RouteId
        +string BusId
        +string DriverId
        +TimeSpan DepartureTime
        +TimeSpan ArrivalTime
        +TripDirection Direction
        +bool IsActive
    }
    class TripStatus {
        <<enumeration>>
        Scheduled
        InProgress
        Completed
        Cancelled
    }
    class TripDirection {
        <<enumeration>>
        Outbound
        Inbound
    }

    IdentityUser <|-- User
    User <|-- Driver
    BusDriver "*" --> "1" Bus
    BusDriver "*" --> "1" Driver
    Trip "*" --> "1" BusDriver
    Trip "*" --> "0..1" Route
    Trip "*" --> "0..1" ServiceCalendar
    Route "1" *-- "*" RouteStop
    RouteStop "*" --> "1" StopPoint
    ServiceCalendar "1" *-- "*" CalendarTripTemplate
    CalendarTripTemplate "*" --> "0..1" Route
    CalendarTripTemplate "*" --> "1" Bus
    CalendarTripTemplate "*" --> "1" Driver
    Trip ..> TripStatus
    Trip ..> TripDirection
```

**Figure 4.5:** Domain model class diagram.

```mermaid
classDiagram
    class TripController {
        +GetAll(date) 
        +GetMyTrips(date)
        +GetById(id)
        +StartTrip(id)
        +CancelStartTrip(id)
        +EndTrip(id)
    }
    class ITripService {
        <<interface>>
        +GetTripsList(date)
        +GetMyTripsAsync(driverId, date)
        +StartTripAsync(id, userId, isAdmin) TripActionResult
        +CancelStartTripAsync(id, userId, isAdmin) TripActionResult
        +EndTripAsync(id, userId, isAdmin) TripActionResult
    }
    class TripService
    class IServiceCalendarService {
        <<interface>>
        +GenerateTripsForDateAsync(calendarId, date)
    }
    class ServiceCalendarService
    class IBusDriverService {
        <<interface>>
        +GetTodayAssignmentByDriverId(driverId)
        +CreateBusDriver(dto)
    }
    class BusDriverService
    class TrackingHub {
        +JoinAdminGroup()
        +SendBusLocation(DriverLocationInputDto)
    }
    class IUnitOfWork {
        <<interface>>
        +Trip
        +BusDriver
        +ServiceCalendar
        +CalendarTripTemplate
        +Save() int
    }
    class UnitOfWork
    class AppTime {
        <<static>>
        +OperationalTimeZone
        +TodayLocalDate
        +GetUtcRangeForLocalDate(date)
        +ToUtc(dateTime)
        +LocalDateAndTimeToUtc(date, time)
    }

    TripController --> ITripService
    ITripService <|.. TripService
    IServiceCalendarService <|.. ServiceCalendarService
    IBusDriverService <|.. BusDriverService
    TrackingHub --> IBusDriverService
    TripService --> IUnitOfWork
    ServiceCalendarService --> IUnitOfWork
    BusDriverService --> IUnitOfWork
    IUnitOfWork <|.. UnitOfWork
    TripService ..> AppTime
    ServiceCalendarService ..> AppTime
    BusDriverService ..> AppTime
```

**Figure 4.6:** Main service classes and their dependencies.

### 4.3.4 Sequence Diagrams

#### (a) Login and Automatic Token Refresh

```mermaid
sequenceDiagram
    actor U as User
    participant FE as React App (apiClient)
    participant AC as AuthController
    participant AS as AuthService
    participant DB as SQL Server

    U->>FE: Enter email and password
    FE->>AC: POST /api/auth/login
    AC->>AS: Login(dto)
    AS->>DB: Find user, check password hash
    AS->>AS: Create JWT (5 min) + random refresh token
    AS->>DB: Save BCrypt hash of refresh token (7 days)
    AS-->>FE: { accessToken, refreshToken }
    FE->>FE: Store tokens, read roles from JWT, open dashboard

    Note over FE: Later, the access token is about to expire
    FE->>AC: POST /api/auth/refresh (both tokens)
    AC->>AS: Refresh(dto)
    AS->>DB: Verify refresh token hash, not expired or revoked
    AS->>DB: Replace with a new refresh token hash (rotation)
    AS-->>FE: New { accessToken, refreshToken }
    FE->>AC: Retry the original request with the new token
```

**Figure 4.7:** Login and token refresh sequence.

#### (b) Real-Time Bus Tracking

```mermaid
sequenceDiagram
    actor Dr as Driver
    participant DP as Driver Portal
    participant H as TrackingHub (SignalR)
    participant BDS as BusDriverService
    participant DB as SQL Server
    participant AD as Admin Fleet Map

    AD->>H: Connect (JWT) and JoinAdminGroup()
    Dr->>DP: Open Driver Portal
    DP->>DP: navigator.geolocation.watchPosition()
    loop Every GPS update (throttled)
        DP->>H: SendBusLocation({ latitude, longitude })
        H->>H: Check role = Driver and coordinates are valid
        H->>BDS: GetTodayAssignmentByDriverId(driverId from JWT)
        BDS->>DB: Find today's assignment (Jordan day, UTC range)
        DB-->>BDS: Assignment with Bus and Driver
        BDS-->>H: BusId, BusNumber, PlateNumber, DriverName
        H-->>AD: ReceiveBusLocation(BusLocationDto)
        AD->>AD: Move bus marker on the map
    end
```

**Figure 4.8:** Real-time tracking sequence. The driver only sends coordinates; the server decides which bus they belong to, so a driver cannot pretend to be another bus.

#### (c) Generating Trips from a Service Calendar

```mermaid
sequenceDiagram
    actor A as Admin
    participant FE as Admin Dashboard
    participant SC as ServiceCalendarController
    participant SS as ServiceCalendarService
    participant DB as SQL Server

    A->>FE: Choose calendar and date, click Generate
    FE->>SC: POST /api/ServiceCalendar/{id}/generate?date=YYYY-MM-DD
    SC->>SS: GenerateTripsForDateAsync(id, date)
    SS->>DB: Load calendar
    SS->>SS: calendar.RunsOnDate(date)?
    alt Calendar does not run on this date
        SS-->>FE: Success = false, message
    else Calendar runs on this date
        SS->>DB: Load active templates, the day's assignments and existing trips
        loop For each template
            SS->>SS: Convert local times to UTC (AppTime)
            alt Same trip already exists
                SS->>SS: Skip (count as skipped)
            else New trip
                SS->>SS: Reuse or create BusDriver assignment
                SS->>SS: Create Trip (Scheduled)
            end
        end
        SS->>DB: Save all changes once
        SS-->>FE: Generated, Skipped, CreatedAssignments counts
    end
    FE->>A: Show summary and refresh the trips list
```

**Figure 4.9:** Calendar-based trip generation sequence.

#### (d) Starting a Trip

```mermaid
sequenceDiagram
    actor Dr as Driver
    participant DP as Driver Portal
    participant TC as TripController
    participant TS as TripService
    participant DB as SQL Server

    Dr->>DP: Click "Start Trip"
    DP->>TC: POST /api/trip/{id}/start (JWT)
    TC->>TS: StartTripAsync(id, userId, isAdmin)
    TS->>DB: Load trip and its BusDriver
    alt Trip not found
        TS-->>TC: NotFound
        TC-->>DP: 404
    else Driver is not assigned to this trip
        TS-->>TC: Forbidden
        TC-->>DP: 403
    else Trip is not Scheduled, or driver already has a trip in progress
        TS-->>TC: InvalidState + message
        TC-->>DP: 400 { message }
    else Allowed
        TS->>DB: Status = InProgress, ActualStartTime = now (UTC)
        TS-->>TC: Success
        TC-->>DP: 200 { id, status, actualStartTime }
        DP->>DP: Reload trips, show route map
    end
```

**Figure 4.10:** Start trip sequence with ownership and status validation.

---

## 4.4 User Interface Design

### 4.4.1 Design Principles

The user interface was designed around the following principles:

1. **Role-based screens:** after login, each user is sent to the screen for their role. Administrators see the Admin Dashboard; drivers see the Driver Portal. Frontend routes are protected by a `RequireRole` component, and the backend enforces the same rules.
2. **Map-first design:** location data is always shown on a map instead of as raw numbers. Stops are created by clicking on the map, routes are previewed on a map, and live buses are shown on the Fleet Map.
3. **Bilingual and RTL support:** every label comes from the `en.js` and `ar.js` translation files. Switching to Arabic changes the whole layout to right-to-left using Tailwind's `rtl:` utilities.
4. **Simple, neutral styling:** a light stone/slate color palette is used. Strong colors are reserved for status (blue = In Progress, amber = Scheduled, green = Completed) and for primary actions (Start Trip, End Trip).
5. **Responsive layout:** the Admin Dashboard is optimized for desktop screens. The Driver Portal works on phones and tablets, with large buttons that are easy to tap while on duty.
6. **Clear feedback:** loading spinners, empty-state messages, confirmation dialogs (for example before cancelling a trip start), and error banners that show the server's message (for example "Driver already has another trip in progress").

### 4.4.2 Screen Map

```mermaid
flowchart TD
    L["Login Page"] -->|Admin| AD["Admin Dashboard"]
    L -->|Driver| DR["Driver Portal"]

    AD --> T1["Live Fleet Map"]
    AD --> T2["Trips (grouped by status)"]
    AD --> T3["Service Calendars and Templates"]
    AD --> T4["Routes (with route map popup)"]
    AD --> T5["Route Stops (ordered sequence)"]
    AD --> T6["Buses"]
    AD --> T7["Drivers"]
    AD --> T8["Stop Points (map picker)"]
    AD --> ATT["Attendance / Bus Assignment Page"]

    DR --> D1["Live Route Map (stops, route line, nearest stop)"]
    DR --> D2["Today's Trips (Start / Cancel Start / End)"]
```

**Figure 4.11:** Navigation structure of the user interface.

### 4.4.3 Main Screens

| Screen | Main elements |
|---|---|
| **Login Page** | Email and password fields, show/hide password, error messages (including rate-limit message), language switch. |
| **Admin Dashboard** | Header with live connection status of the SignalR hub and a refresh button; a tab bar with item counts (Fleet Map, Trips, Calendars, Routes, Route Stops, Buses, Drivers, Stops); a global search box that filters the active table. |
| **Live Fleet Map** | MapLibre map centered on Irbid, purple circles for drop-off points, red circles for pickup points, and a bus marker for each active bus showing bus number and driver name. |
| **Trips Tab** | Date picker, status filter (All / In Progress / Scheduled / Completed) with counts, trips grouped into sections, and buttons to add a trip or generate trips from a calendar. |
| **Calendars Tab** | List of service calendars with weekday badges and date ranges; a popup to manage trip templates; a popup to generate trips for a chosen date. |
| **Stops Tab** | Table of stops plus a form where the location is chosen by clicking on a map (`LocationPickerMap`). |
| **Routes / Route Stops Tabs** | Route list with a "view on map" popup (`RouteMapModal`) and a table to add stops to a route with order and estimated minutes. |
| **Attendance Page** | Date selector, list of daily bus–driver assignments, and a form to assign a bus to a driver. |
| **Driver Portal** | Live route map of the selected trip (numbered stops, street-following line, driver's own bus marker, "closest stop" highlight, "center on bus" and "fit route" buttons), an ordered stop list, and today's trips table with Start / Cancel Start / End buttons. |

---

## 4.5 System Implementation

### 4.5.1 Development Environment

| Category | Tool / Technology | Version | Purpose |
|---|---|---|---|
| Operating system | Fedora Linux | — | Development machine (laptop). |
| Backend framework | .NET SDK / ASP.NET Core Web API | 10.0 | REST API, dependency injection, middleware. |
| ORM | Entity Framework Core (SQL Server provider) | 10.0.11 | Database access, code-first migrations. |
| Database | Microsoft SQL Server | — | Relational data storage. |
| Authentication | ASP.NET Core Identity, JWT Bearer, BCrypt.Net-Next | 10.0 / 4.2.0 | User store, password hashing, tokens, refresh-token hashing. |
| Real-time | ASP.NET Core SignalR (server) / `@microsoft/signalr` (client) | 10.0 | WebSocket communication for live tracking. |
| API documentation | OpenAPI + Swagger UI | — | Exploring and testing endpoints during development. |
| Frontend library | React / React DOM | 19.2 | User interface. |
| Build tool | Vite | 8.2 | Development server and production build. |
| Routing (frontend) | React Router | 7.18 | Page navigation and protected routes. |
| Styling | Tailwind CSS | 4.3 | Utility-first styling and RTL support. |
| Maps | MapLibre GL JS + react-map-gl | 6.15 / 8.1 | Interactive vector maps. |
| Map data | CartoDB Voyager tiles, OSRM public API | — | Basemap and street-following route geometry. |
| Icons | lucide-react | 1.37 | UI icons. |
| Testing | xUnit, Moq, EF Core SQLite in-memory | 2.9 / 4.20 / 10.0.11 | Automated unit tests (Chapter 5). |
| Code editor | Visual Studio Code | — | Editing and debugging. |
| Version control | Git | — | Source code history. |

### 4.5.2 Implementation of Main Modules

#### (1) Authentication and Authorization

- **Login:** `AuthService.Login` finds the user by email and checks the password with ASP.NET Core Identity. On success it creates a **JWT access token** valid for 5 minutes. The token contains the user ID (`NameIdentifier`), email, name, and roles.
- **Refresh token rotation:** a 64-byte random refresh token is generated, and only its **BCrypt hash** is saved in the `Users` table with a 7-day expiry. Each refresh replaces it with a new token, so a stolen old token cannot be reused. Logout clears the hash and records `RefreshTokenRevokedAt`.
- **Frontend:** `apiClient.fetchWithAuth` adds the `Authorization: Bearer` header. If the token is close to expiry, `getValidAccessToken` refreshes it first; if the server returns `401`, the request is retried once after refreshing. Multiple simultaneous refreshes are merged into one request.
- **Authorization:** controllers use `[Authorize(Roles = "Admin")]` or `[Authorize(Roles = "Admin,Driver")]`. Registration of new users is restricted to administrators. The login and refresh endpoints are protected by a fixed-window **rate limiter** (5 requests per minute per IP address).
- **Ownership checks:** a driver can only read or change their own trips and assignments. The user ID is always taken from the JWT, never from the request body.

#### (2) Fleet, Stop and Route Management

Each entity (buses, drivers, stops, routes, route stops) has a controller, a service, and a repository. On the frontend, the generic `useCrudTab` hook and `createCrudService` factory provide the same add/edit/delete/search behavior for every tab, which removed a lot of duplicated code.

- **Map-based stop creation:** `LocationPickerMap` lets the administrator click on the map to place a stop. The latitude and longitude fields are filled automatically, and a marker shows the selected point.
- **Route preview:** `RouteMapModal` loads the ordered stops of a route and draws numbered markers and the route line.

#### (3) Attendance and Bus Assignment

`BusDriverService.CreateBusDriver` stores the assignment with a UTC `CreatedAt`. Before saving, it checks whether the same driver and bus were already assigned on the same **Jordan calendar day**, to avoid duplicates. `GetTodayAssignmentByDriverId` returns the driver's bus for today; it is used by the Driver Portal and by the tracking hub.

#### (4) Trip Management and the Trip Status State Machine

`TripService` implements the trip life cycle. Every action loads the trip, checks ownership, and checks that the change is allowed in the current state. The state machine is described in Section 4.5.3 (Algorithm 5).

- `GET /api/trip?date=` (Admin) returns all trips of a Jordan calendar day.
- `GET /api/trip/my?date=` (Driver) returns only the current driver's trips, filtered in the database.
- `POST /api/trip/{id}/start`, `/cancel-start`, `/end` change the status and record `ActualStartTime` / `ActualArrivalTime` in UTC.

On the frontend, `useGroupedTrips` groups the trips by status, and `TripStatusFilterBar` lets the user filter them.

#### (5) Service Calendars and Automatic Trip Generation

A `ServiceCalendar` defines *when* service runs (a date range plus weekday flags). Its `CalendarTripTemplate` records define *what* runs each day (route, bus, driver, departure, arrival, direction). `ServiceCalendarService.GenerateTripsForDateAsync` turns the templates into real trips for one date (Algorithm 1). The administrator uses `CalendarsTab`, `CalendarTemplatesModal`, and `GenerateTripsModal` on the frontend.

#### (6) Real-Time Tracking

- **Driver side (`useDriverLocationSender`):** after loading today's assignment, the hook starts `navigator.geolocation.watchPosition` with high accuracy. Updates are throttled (Algorithm 4) and sent with `trackingHubService.sendDriverLocation`, which only sends `{ latitude, longitude }`.
- **Server side (`TrackingHub`):** the hub requires an authenticated user. `SendBusLocation` checks that the caller has the Driver role, validates the coordinates (latitude −90 to 90, longitude −180 to 180, not NaN/Infinity, not 0,0), finds today's assignment using the driver ID from the JWT, and broadcasts a `BusLocationDto` (bus ID, bus number, plate, driver name, coordinates, UTC timestamp) to the `Admins` group.
- **Admin side (`useAdminPage` + `FleetMap`):** the admin connects with automatic reconnection, joins the `Admins` group, and keeps a dictionary of the latest location per bus ID. Each update moves the matching marker.
- **Browser connection:** because browsers cannot send custom headers on WebSocket connections, the JWT is sent in the `access_token` query string, and the server reads it only for the `/trackingHub` path.

#### (7) Driver Portal

`useDriverPage` loads the driver's trips, chooses which trip to show (the one in progress, or the one the driver selected), and loads that route's stops. `DriverRouteMap` shows the route line, numbered stops (green = first, red = last), the driver's own bus marker, and highlights the nearest stop (Algorithm 3). Errors from the server, such as trying to start a second trip, are shown in a dismissible banner.

#### (8) Bilingual Support

`LanguageContext` stores the selected language, provides the translation object `t`, and sets the page direction (`dir="rtl"` for Arabic). Components never contain hard-coded text; they use keys such as `t.startTrip`.

### 4.5.3 Algorithms Used

#### Algorithm 1: Calendar-Based Trip Generation

**Input:** calendar ID, target date (Jordan local date).
**Output:** number of generated trips, skipped duplicates, and created assignments.

```text
1.  calendar ← load calendar by ID
2.  IF calendar not found → return failure
3.  IF NOT calendar.RunsOnDate(targetDate) → return failure ("does not operate on this day")
4.  templates ← active templates of calendar, ordered by DepartureTime
5.  IF templates is empty → return failure
6.  (startUtc, endUtc) ← UTC range of targetDate in Jordan time
7.  assignments ← BusDriver records with CreatedAt in [startUtc, endUtc)
8.  existingTrips ← Trips with ScheduledStartTime in [startUtc, endUtc)
9.  FOR EACH template t:
10.     start   ← LocalDateAndTimeToUtc(targetDate, t.DepartureTime)
11.     IF t.ArrivalTime ≥ t.DepartureTime
12.         arrival ← LocalDateAndTimeToUtc(targetDate, t.ArrivalTime)
13.     ELSE                                   // trip passes midnight
14.         arrival ← LocalDateAndTimeToUtc(targetDate + 1 day, t.ArrivalTime)
15.     IF a trip with same route, direction, start, driver and bus exists
16.         skipped ← skipped + 1; CONTINUE
17.     a ← assignment for (t.DriverId, t.BusId) in assignments
18.     IF a is null
19.         a ← new BusDriver(t.DriverId, t.BusId, CreatedAt = 06:00 local on targetDate)
20.         add a; createdAssignments ← createdAssignments + 1
21.     add new Trip(a, t.Route, start, arrival, t.Direction, Status = Scheduled)
22.     generated ← generated + 1
23. save all changes in one transaction
24. return (generated, skipped, createdAssignments)
```

`RunsOnDate` returns true only if the calendar is active, the date is between `StartDate` and `EndDate` (both included), and the flag for that weekday is set. The duplicate check (step 15) makes the operation safe to run more than once for the same day.

#### Algorithm 2: Operational Timezone Handling (`AppTime`)

The server stores time in UTC, but users think in Jordan local time (UTC+3). Mixing the two caused real bugs, for example a driver opening the portal between 00:00 and 03:00 received *yesterday's* bus, because the UTC date was still the previous day. The static `AppTime` helper solves this in one place:

- The operational timezone is resolved once: `APP_TIMEZONE` environment variable → `Asia/Amman` (Linux) → `Jordan Standard Time` (Windows) → UTC.
- **Day range:** a local date D is converted into the half-open UTC interval `[D 00:00 local, (D+1) 00:00 local)`. For 2026-12-14 this is `[2026-12-13 21:00Z, 2026-12-14 21:00Z)`. Using `< next midnight` instead of `≤ 23:59:59` also includes fractional seconds.
- **ToUtc:** values marked UTC are kept; local values are converted; unspecified values are treated as Jordan time.
- **LocalDateAndTimeToUtc:** combines a date and a wall-clock time (for example 08:00) in Jordan time and converts it to UTC (05:00Z).

#### Algorithm 3: Nearest Stop Detection (Haversine Formula)

The Driver Portal highlights the stop closest to the bus. The straight-line distance on the Earth's surface between the bus position $(\varphi_1, \lambda_1)$ and each stop $(\varphi_2, \lambda_2)$ is computed with the Haversine formula:

$$
a = \sin^2\left(\frac{\Delta\varphi}{2}\right) + \cos\varphi_1 \cos\varphi_2 \sin^2\left(\frac{\Delta\lambda}{2}\right)
$$

$$
d = 2R \cdot \operatorname{atan2}\left(\sqrt{a}, \sqrt{1-a}\right), \quad R = 6{,}371{,}000 \text{ m}
$$

The stop with the smallest $d$ is marked as the "closest stop". The calculation runs again every time a new GPS position arrives.

#### Algorithm 4: GPS Update Throttling

Sending every GPS reading would waste battery and network data, while sending too rarely would make the map lag. A new position is sent only when one of these conditions is true:

```text
IF no position has been sent yet
   OR (at least 5 seconds passed AND the bus moved more than about 3 meters)
   OR at least 15 seconds passed (heartbeat, so admins know the bus is still online)
THEN send the position and remember its time and coordinates
```

Positions are not sent until the driver's bus assignment has been loaded, and the first position after that is sent immediately.

#### Algorithm 5: Trip Status State Machine

```mermaid
stateDiagram-v2
    [*] --> Scheduled: Trip created or generated
    Scheduled --> InProgress: Start (owner or Admin, and no other trip in progress)
    InProgress --> Scheduled: Cancel start (pressed by mistake)
    InProgress --> Completed: End
    Completed --> [*]
```

**Figure 4.12:** Trip status state machine.

| Action | Allowed only when | Effect | Otherwise |
|---|---|---|---|
| Start | Status is `Scheduled`, and the driver has no other trip `InProgress` | `InProgress`, `ActualStartTime = now (UTC)` | `400 InvalidState` |
| Cancel start | Status is `InProgress` | `Scheduled`, `ActualStartTime = null` | `400 InvalidState` |
| End | Status is `InProgress` | `Completed`, `ActualArrivalTime = now (UTC)` | `400 InvalidState` |
| Any action by another driver | — | — | `403 Forbidden` |

#### Algorithm 6: Street-Following Route Line with Fallback

To draw a realistic route, the ordered stop coordinates are sent to the OSRM routing service (`/route/v1/driving/lng,lat;lng,lat;...`), which returns the road path as GeoJSON. If OSRM is not reachable, the map falls back to straight lines between the stops in their sequence order, so the route is always visible.

---

## 4.6 Screenshots of the Implemented System

| Figure | Screen | What the screenshot should show |
|---|---|---|
| Figure 4.13 | Login Page | The login form (English), and optionally the Arabic RTL version. |
| Figure 4.14 | Admin Dashboard – Live Fleet Map | The tab bar with counts, the hub status "Connected", pickup/drop-off stops, and at least one live bus marker with its tooltip. |
| Figure 4.15 | Trips Tab | Trips grouped into In Progress, Scheduled and Completed sections, with the status filter bar. |
| Figure 4.16 | Add / Edit Trip Form | The trip form with driver–bus assignment, route, calendar and times. |
| Figure 4.17 | Service Calendars Tab | A calendar with weekday badges and date range. |
| Figure 4.18 | Calendar Templates Popup | The list of templates (route, bus, driver, departure, arrival). |
| Figure 4.19 | Generate Trips Popup | The result summary (generated, skipped, assignments created). |
| Figure 4.20 | Stop Point Form with Map Picker | Selecting a stop location by clicking on the map. |
| Figure 4.21 | Route Map Popup | A route drawn on the map with numbered stops. |
| Figure 4.22 | Route Stops Tab | Ordered stops of a route with estimated minutes. |
| Figure 4.23 | Buses and Drivers Tabs | The buses table and the drivers table. |
| Figure 4.24 | Attendance Page | Daily bus–driver assignments and the assign form. |
| Figure 4.25 | Driver Portal – Route Map | The active trip's route line, numbered stops, the driver's bus marker and the "closest stop" badge. |
| Figure 4.26 | Driver Portal – Today's Trips | Trips with Start, Cancel Start and End buttons, and an error banner example. |
| Figure 4.27 | Arabic Interface | Any main screen in Arabic to show RTL support. |

**Example of how to insert a screenshot in Markdown:**

```markdown
![Figure 4.14: Admin Dashboard – Live Fleet Map](images/fleet_map.png)
```

---

## 4.7 Summary

This chapter presented the design and implementation of BusManager. The backend was built with ASP.NET Core using **Clean Architecture**, separating the Domain, Application, Infrastructure and API layers, and using the Repository, Unit of Work, Dependency Injection and DTO patterns. The frontend was built as a React single-page application organized into pages, components, custom hooks and services, with full Arabic and English support.

The relational database was designed around ten main tables, with daily driver–bus assignments (`BusesDrivers`) linking drivers, buses and trips, and a GTFS-inspired service calendar model (`ServiceCalendars` and `CalendarTripTemplates`) supporting automatic trip generation. All timestamps are stored in UTC and converted using a central `AppTime` helper for the Jordan operational timezone.

The main interactions—login with rotating refresh tokens, real-time tracking over SignalR, calendar-based trip generation, and trip status changes—were described with sequence diagrams. Security was enforced through JWT authentication, role-based authorization, ownership checks, server-side bus resolution in the tracking hub, input validation, and rate limiting. The chapter also explained the algorithms used: trip generation, timezone conversion, Haversine nearest-stop detection, GPS throttling, the trip status state machine, and route drawing with OSRM and a straight-line fallback.

The next chapter, **Chapter 5: Testing, Results, and Conclusion**, evaluates the implemented system using automated unit tests and manual test cases, discusses the results, and presents the conclusion and future work.
