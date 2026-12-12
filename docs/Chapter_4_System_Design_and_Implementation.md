# Chapter 4: System Design and Implementation

## 4.1 Introduction

Moving from requirements analysis to a working software system requires a well-structured architectural blueprint and disciplined engineering practices. While Chapter 3 established *what* the system must accomplish, this chapter explains *how* **BusManager** is architected, modeled, and implemented across both its backend and frontend subsystems.

This chapter first presents the overall client-server and real-time WebSocket architecture, detailing the four-layer **Clean Architecture** adopted on the ASP.NET Core backend and the modular **Custom-Hook Architecture** implemented on the React frontend. It then provides the detailed system design—covering functional modules, the normalized relational database schema in Microsoft SQL Server, the structural class diagram, and behavioral sequence diagrams for core workflows. Next, the chapter discusses the bilingual (Arabic RTL / English LTR) user interface design, specifies the development environment and concrete module implementations, formalizes the geospatial and scheduling algorithms used in the system, and concludes with visual documentation placeholders of the implemented screens.

---

## 4.2 System Architecture

**BusManager** follows a decoupled, full-stack **Single-Page Application (SPA) + RESTful API + Real-Time WebSocket Hub** architecture, organized around strict separation of concerns.

```mermaid
flowchart LR
    subgraph Clients["Client Layer (Web Browsers)"]
        AdminUI["Admin Control Panel (React SPA)"]
        DriverUI["Driver Operational Portal (React SPA + GPS API)"]
    end

    subgraph External["External Geospatial Services"]
        Carto["CartoDB Voyager Vector Tiles"]
        OSRM["OSRM Street Routing API"]
    end

    subgraph Backend["Backend Server (ASP.NET Core 10.0 - Clean Architecture)"]
        API["Presentation Layer (BusManager.Api)\nControllers, JWT Auth, Rate Limiter, SignalR Hub"]
        APP["Application Layer (BusManager.Application)\nBusiness Services, DTOs, Interfaces"]
        DOM["Domain Layer (BusManager.Domain)\nCore Entities & Domain Logic"]
        INF["Infrastructure Layer (BusManager.Infrastructure)\nEF Core DbContext, Generic Repository, UnitOfWork"]
    end

    subgraph Storage["Persistence Layer"]
        SQL[("Microsoft SQL Server\nBusManagerDb")]
    end

    AdminUI <-->|"HTTPS REST (JSON + JWT)"| API
    DriverUI <-->|"HTTPS REST (JSON + JWT)"| API
    DriverUI -->|"WSS SignalR (SendBusLocation)"| API
    API -->|"WSS SignalR (ReceiveBusLocation)"| AdminUI

    AdminUI <-->|"Map Tiles & Road Polylines"| External
    DriverUI <-->|"Map Tiles & Road Polylines"| External

    API --> APP
    APP --> DOM
    INF --> APP
    INF --> DOM
    INF <-->|"EF Core / T-SQL"| SQL
```

### 4.2.1 Backend Clean Architecture (4 Layers)

The backend solution is partitioned into four independent C# projects adhering to the Dependency Inversion Principle (inner layers never depend on outer layers):

1. **Domain Layer (`BusManager.Domain`)**: The innermost core of the system. It contains enterprise entities (`User`, `Driver`, `Bus`, `BusDriver`, `StopPoint`, `Route`, `RouteStop`, `ServiceCalendar`, `CalendarTripTemplate`, and `Trip`), enumerations (`UserRole`, `TripDirection`, `TripStatus`), and pure domain rules such as `ServiceCalendar.RunsOnDate(DateTime date)`. It has zero dependencies on web frameworks or external APIs.
2. **Application Layer (`BusManager.Application`)**: Orchestrates business use cases. It defines Data Transfer Objects (DTOs), repository contracts (`IRepository<T>`, `IUnitOfWork`), and service implementations (`AuthService`, `BusService`, `DriverService`, `BusDriverService`, `StopPointService`, `RouteService`, `RouteStopService`, `ServiceCalendarService`, `CalendarTripTemplateService`, and `TripService`).
3. **Infrastructure Layer (`BusManager.Infrastructure`)**: Provides concrete data-access implementations using Entity Framework Core (`ApplicationDbContext` inheriting from `IdentityDbContext<User>`), SQL Server migrations, the generic `Repository<T>` class, and transactional coordination through `UnitOfWork`.
4. **Presentation / API Layer (`BusManager.Api`)**: The entry point of the backend. It hosts RESTful controllers, ASP.NET Core Identity Core configuration, JWT Bearer authentication middleware, fixed-window IP rate limiting, CORS policies, OpenAPI/Swagger documentation, and the real-time SignalR `TrackingHub`.

### 4.2.2 Frontend Modular & Hook-Driven Architecture

The React frontend (`frontend/src/`) enforces a strict separation between **presentational UI components** and **stateful business/network logic**:

* **Configuration & API Client Layer (`src/config/`, `src/services/`)**: Centralizes endpoint definitions (`api.config.js`), an authenticated `fetchWithAuth` HTTP client with automatic silent `401` token refresh and retry (`apiClient.js`), a reusable `createCrudService` factory, domain service modules (`busService.js`, `driverService.js`, `routeService.js`, `stopService.js`, `tripService.js`, `attendanceService.js`, `calendarService.js`), and the SignalR WebSocket manager (`trackingHubService.js`).
* **Custom Hooks Layer (`src/hooks/`, `src/hooks/forms/`)**: Encapsulates all state management, data fetching, validation, search filtering (`useTableSearch`), generic CRUD modal workflows (`useCrudTab`), geospatial computations (`useFleetMap`, `useLocationPickerMap`, `useRouteMapModal`, `useDriverRouteMap`), GPS telemetry broadcasting (`useDriverLocationSender`), and modal form state (`useBusForm`, `useStopForm`, `useTripForm`, `useCalendarForm`, etc.).
* **Presentational View Layer (`src/pages/`, `src/components/`, `src/locales/`)**: Stateless, responsive Tailwind CSS views grouped by functional domain (`admin/buses`, `admin/drivers`, `admin/routes`, `admin/routeStops`, `admin/stops`, `admin/trips`, `admin/calendars`, `attendance`, `driver`, `myMap`, and `common` UI primitives), backed by Arabic and English translation dictionaries.

---

## 4.3 System Design

### 4.3.1 System Components / Modules

The system is decomposed into six cohesive functional modules:

| Module | Primary Responsibility | Key Backend & Frontend Artifacts |
| :--- | :--- | :--- |
| **1. Authentication & RBAC Security** | User registration, login, short-lived JWT access token issuance, BCrypt-hashed refresh token rotation, logout revocation, and login rate limiting. | `AuthController`, `AuthService`, `AuthContext.jsx`, `authService.js`, `LoginPage.jsx` |
| **2. Fleet & Personnel Management** | Full CRUD administration of buses (number, plate number, seat capacity, active status) and drivers (name, license number, contact info), enforcing uniqueness rules. | `BusController`, `DriverController`, `BusesTab.jsx`, `DriversTab.jsx` |
| **3. Geospatial Route & Stop Sequencing** | Interactive map-based creation of pickup/drop-off stop points, route definition, ordered assignment of stops along routes (`SequenceOrder`, `EstimatedMinutesFromStart`), and street-level route visualization. | `StopController`, `RouteController`, `RouteStopController`, `LocationPickerMap.jsx`, `RouteMapModal.jsx` |
| **4. Daily Attendance & Bus Dispatch** | Daily pairing of present drivers with active buses (`BusDriver`), live attendance rate KPI calculation, and date-filtered dispatch history. | `BusDriverController`, `BusDriverService`, `BusDriverPage.jsx`, `useAttendance.js` |
| **5. Service Calendar & Trip Lifecycle Engine** | Definition of recurring semester/weekly calendars (`ServiceCalendar`), timeless recurring trip slots (`CalendarTripTemplate`), 1-click automated daily trip generation, and real-time trip execution (`Scheduled` → `InProgress` → `Completed`). | `ServiceCalendarController`, `CalendarTripTemplateController`, `TripController`, `CalendarsTab.jsx`, `TripsTab.jsx` |
| **6. Real-Time GPS Telemetry & Driver Navigation** | Continuous browser GPS capture on driver devices, SignalR WebSocket streaming to the `"Admins"` monitoring group, live fleet map rendering, and driver active-route navigation with nearest-stop detection. | `TrackingHub`, `trackingHubService.js`, `useDriverLocationSender.js`, `FleetMap.jsx`, `DriverRouteMap.jsx` |

---

### 4.3.2 Database Design

The persistence layer uses **Microsoft SQL Server** managed via Entity Framework Core Code-First migrations. The schema is normalized to **Third Normal Form (3NF)** and uses **Table-Per-Hierarchy (TPH)** inheritance for `User` and `Driver` (stored in the `Users` table with a `Discriminator` column), alongside ASP.NET Identity role tables (`Roles`, `UserRoles`).

#### Entity-Relationship Diagram (ERD)

```mermaid
erDiagram
    Users ||--o{ UserRoles : "assigned"
    Roles ||--o{ UserRoles : "grants"
    Users ||--o{ BusesDrivers : "DriverId (TPH Driver)"
    Buses ||--o{ BusesDrivers : "BusId"
    BusesDrivers ||--o{ Trips : "BusDriverId"
    Routes ||--o{ Trips : "RouteId"
    ServiceCalendars ||--o{ Trips : "ServiceCalendarId"
    ServiceCalendars ||--o{ CalendarTripTemplates : "ServiceCalendarId"
    Routes ||--o{ CalendarTripTemplates : "RouteId"
    Buses ||--o{ CalendarTripTemplates : "BusId"
    Users ||--o{ CalendarTripTemplates : "DriverId"
    Routes ||--o{ RouteStops : "RouteId"
    StopPoints ||--o{ RouteStops : "StopPointId"

    Users {
        nvarchar_450 Id PK
        nvarchar_max Name
        nvarchar_256 Email
        nvarchar_256 NormalizedUserName UK
        nvarchar_max PasswordHash
        nvarchar_21 Discriminator "User | Driver"
        nvarchar_max LicenseNumber "Driver only"
        nvarchar_max RefreshTokenHash
        datetime2 RefreshTokenExpiresAt
        datetime2 RefreshTokenRevokedAt
    }

    Buses {
        nvarchar_450 Id PK
        int Number
        nvarchar_max PlateNumber
        int Capacity
        bit IsActive
    }

    BusesDrivers {
        nvarchar_450 Id PK
        nvarchar_450 BusId FK
        nvarchar_450 DriverId FK
        datetime2 CreatedAt
    }

    StopPoints {
        nvarchar_450 Id PK
        nvarchar_100 Name
        nvarchar_255 Address
        decimal_9_6 Latitude
        decimal_9_6 Longitude
        bit IsDropPoint
        bit IsActive
    }

    Routes {
        nvarchar_450 Id PK
        nvarchar_200 Name
        nvarchar_50 Code
    }

    RouteStops {
        nvarchar_450 RouteId PK, FK
        nvarchar_450 StopPointId PK, FK
        int SequenceOrder
        int EstimatedMinutesFromStart
    }

    ServiceCalendars {
        nvarchar_450 Id PK
        nvarchar_150 Name
        datetime2 StartDate
        datetime2 EndDate
        bit Sunday
        bit Monday
        bit Tuesday
        bit Wednesday
        bit Thursday
        bit Friday
        bit Saturday
        bit IsActive
    }

    CalendarTripTemplates {
        nvarchar_450 Id PK
        nvarchar_450 ServiceCalendarId FK
        nvarchar_450 RouteId FK
        nvarchar_450 BusId FK
        nvarchar_450 DriverId FK
        time DepartureTime
        time ArrivalTime
        int Direction
        nvarchar_500 Notes
        bit IsActive
    }

    Trips {
        nvarchar_450 Id PK
        nvarchar_450 BusDriverId FK
        nvarchar_450 RouteId FK
        nvarchar_450 ServiceCalendarId FK
        int Status
        datetime2 ScheduledStartTime
        datetime2 ActualStartTime
        datetime2 ScheduledArrivalTime
        datetime2 ActualArrivalTime
        int Direction
        nvarchar_max Notes
    }
```

#### Key Relational & Referential Integrity Design Decisions

1. **Composite Primary Key on `RouteStops` (`RouteId`, `StopPointId`)**: Guarantees at the database level that the same stop point cannot be added twice to the same route while storing route-specific attributes (`SequenceOrder` and `EstimatedMinutesFromStart`).
2. **Fixed-Precision Geospatial Coordinates (`decimal(9, 6)`)**: `StopPoint.Latitude` and `StopPoint.Longitude` use exact decimal precision (`9` digits total, `6` after the decimal point), providing ~11 cm sub-meter positional resolution without floating-point rounding drift.
3. **Separation of Recurring Templates vs. Dated Trips**: `CalendarTripTemplates` stores date-independent `time` (`TimeSpan`) columns (`DepartureTime`, `ArrivalTime`), whereas `Trips` stores concrete `datetime2` timestamps (`ScheduledStartTime`, `ActualStartTime`) and links to a daily `BusDriver` attendance record.
4. **Non-Destructive Historical Preservation (`ON DELETE SET NULL`)**: Foreign keys from `Trips.ServiceCalendarId` and `CalendarTripTemplates.RouteId` use `DeleteBehavior.SetNull` (and `RouteService.DeleteRoute` detaches linked trips), ensuring that deleting a route or semester calendar never wipes out historical completed trip records. Conversely, deleting a `ServiceCalendar` cascades (`DeleteBehavior.Cascade`) to its own `CalendarTripTemplates`.

---

### 4.3.3 Class Diagram

The structural class diagram below illustrates the core domain entities, repository and unit-of-work abstractions, application services, and API/Hub endpoints.

```mermaid
classDiagram
    class User {
        +string Id
        +string Name
        +string Email
        +string? RefreshTokenHash
        +DateTime? RefreshTokenExpiresAt
        +DateTime? RefreshTokenRevokedAt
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
        +string? Address
        +decimal Latitude
        +decimal Longitude
        +bool IsDropPoint
        +bool IsActive
    }

    class Route {
        +string Id
        +string Name
        +string Code
    }

    class RouteStop {
        +string RouteId
        +string StopPointId
        +int SequenceOrder
        +int? EstimatedMinutesFromStart
    }

    class ServiceCalendar {
        +string Id
        +string Name
        +DateTime StartDate
        +DateTime EndDate
        +bool Sunday..Saturday
        +bool IsActive
        +RunsOnDate(DateTime date) bool
    }

    class CalendarTripTemplate {
        +string Id
        +string ServiceCalendarId
        +string? RouteId
        +string BusId
        +string DriverId
        +TimeSpan DepartureTime
        +TimeSpan ArrivalTime
        +TripDirection Direction
        +bool IsActive
    }

    class Trip {
        +string Id
        +string BusDriverId
        +string? RouteId
        +string? ServiceCalendarId
        +TripStatus Status
        +DateTime ScheduledStartTime
        +DateTime? ActualStartTime
        +DateTime ScheduledArrivalTime
        +DateTime? ActualArrivalTime
        +TripDirection Direction
        +string? Notes
    }

    class IRepository~T~ {
        <<interface>>
        +Add(T entity) void
        +Update(T entity) void
        +Delete(T entity) void
        +Get(filter, includeProperties, tracked) Task~T~
        +GetAll(filter, includeProperties) Task~IEnumerable~
    }

    class IUnitOfWork {
        <<interface>>
        +IBusRepository Bus
        +IDriverRepository Driver
        +IStopPointRepository Stop
        +ITripRepository Trip
        +IBusDriverRepository BusDriver
        +IRouteRepository Route
        +IRouteStopRepository RouteStop
        +IServiceCalendarRepository ServiceCalendar
        +ICalendarTripTemplateRepository CalendarTripTemplate
        +Save() int
    }

    class ServiceCalendarService {
        -IUnitOfWork _unitOfWork
        +GetAllCalendars() Task
        +CreateCalendar(ServiceCalendarDto dto) Task
        +GenerateTripsForDateAsync(string calendarId, DateTime targetDate) Task
    }

    class TripService {
        -IUnitOfWork _unitOfWork
        +GetTripsList(DateTime? date) Task
        +CreateAsync(TripDto dto) Task
        +StartTripAsync(string id) Task
        +EndTripAsync(string id) Task
    }

    class TrackingHub {
        +JoinAdminGroup() Task
        +SendBusLocation(BusLocationDto location) Task
    }

    User <|-- Driver
    Bus "1" <-- "*" BusDriver
    Driver "1" <-- "*" BusDriver
    BusDriver "1" <-- "*" Trip
    Route "0..1" <-- "*" Trip
    ServiceCalendar "0..1" <-- "*" Trip
    ServiceCalendar "1" <-- "*" CalendarTripTemplate
    Route "1" <-- "*" RouteStop
    StopPoint "1" <-- "*" RouteStop
    IUnitOfWork ..> IRepository~T~ : exposes
    ServiceCalendarService --> IUnitOfWork : uses
    TripService --> IUnitOfWork : uses
```

---

### 4.3.4 Sequence Diagrams

#### 1. JWT Authentication & Silent Refresh-Token Rotation Flow

Access tokens are deliberately short-lived (5 minutes) to minimize exposure, while 7-day refresh tokens are hashed with BCrypt in SQL Server and rotated silently whenever an API call encounters a `401 Unauthorized` response.

```mermaid
sequenceDiagram
    actor User as Admin / Driver
    participant SPA as React SPA (apiClient.js)
    participant Auth as AuthController / AuthService
    participant API as Protected API Controller
    participant DB as SQL Server (Users)

    User->>SPA: Enter Email & Password
    SPA->>Auth: POST /api/auth/login (Rate-Limited)
    Auth->>DB: Verify Email & PasswordHash
    Auth->>Auth: Generate 5-min JWT + 64-byte RefreshToken
    Auth->>DB: Save BCrypt.Hash(RefreshToken), ExpiresAt (+7d)
    Auth-->>SPA: 200 OK { accessToken, refreshToken }

    Note over SPA,API: Later, after 5 minutes (AccessToken expired)
    SPA->>API: GET /api/trip (Bearer expiredToken)
    API-->>SPA: 401 Unauthorized
    SPA->>Auth: POST /api/auth/refresh { accessToken, refreshToken }
    Auth->>Auth: Extract userId from expired JWT signature
    Auth->>DB: Load User, check RevokedAt == null & BCrypt.Verify()
    Auth->>DB: Rotate new BCrypt RefreshTokenHash
    Auth-->>SPA: 200 OK { newAccessToken, newRefreshToken }
    SPA->>API: Retry GET /api/trip (Bearer newAccessToken)
    API-->>SPA: 200 OK [ TripListDto... ]
```

#### 2. Automated Daily Trip Generation from `ServiceCalendar`

```mermaid
sequenceDiagram
    actor Admin
    participant UI as GenerateTripsModal (React)
    participant Ctrl as ServiceCalendarController
    participant Svc as ServiceCalendarService
    participant UoW as UnitOfWork / SQL Server

    Admin->>UI: Select Calendar & Target Date, click "Generate"
    UI->>Ctrl: POST /api/ServiceCalendar/{id}/generate?date=2026-11-29
    Ctrl->>Svc: GenerateTripsForDateAsync(id, targetDate)
    Svc->>UoW: Get ServiceCalendar by id
    Svc->>Svc: Validate calendar.RunsOnDate(targetDay)
    Svc->>UoW: Load active CalendarTripTemplates (ordered by DepartureTime)
    Svc->>UoW: Bulk preload targetDay BusDrivers & existing Trips

    loop For each CalendarTripTemplate
        Svc->>Svc: Combine targetDay + DepartureTime / ArrivalTime
        alt Identical Trip already exists
            Svc->>Svc: Increment skippedTrips
        else New Trip needed
            opt BusDriver assignment missing on targetDay
                Svc->>UoW: Queue new BusDriver attendance record
            end
            Svc->>UoW: Queue new Scheduled Trip linked to BusDriverId
        end
    end

    Svc->>UoW: Save() (Single atomic transaction)
    Svc-->>Ctrl: GenerateCalendarTripsResultDto
    Ctrl-->>UI: 200 OK { generatedTripsCount, skippedTripsCount, createdAssignmentsCount }
    UI->>UI: Refresh Admin Trips Table for targetDate
```

#### 3. Real-Time Bus GPS Tracking & Active Trip Execution

```mermaid
sequenceDiagram
    actor Driver
    participant DriverUI as Driver Portal (Browser GPS)
    participant Hub as SignalR TrackingHub
    participant TripAPI as TripController
    participant AdminUI as Admin Live Fleet Map

    AdminUI->>Hub: Connect WSS /trackingHub?access_token=JWT
    AdminUI->>Hub: Invoke JoinAdminGroup()
    Hub->>Hub: Verify Role == "Admin", add to "Admins" group

    Driver->>DriverUI: Open Driver Panel & Click "Start Trip"
    DriverUI->>TripAPI: POST /api/trip/{id}/start
    TripAPI-->>DriverUI: 200 OK (Status = InProgress, ActualStartTime = UtcNow)
    DriverUI->>DriverUI: Render DriverRouteMap (OSRM path + ordered stops)

    loop watchPosition (Moved > 3m & >= 5s, or 15s heartbeat)
        DriverUI->>DriverUI: Capture GPS (lat, lng, accuracy) & update Nearest Stop
        DriverUI->>Hub: Invoke SendBusLocation({ busId, latitude, longitude })
        Hub->>Hub: Verify Role == "Driver"
        Hub-->>AdminUI: Broadcast ReceiveBusLocation({ busId, latitude, longitude })
        AdminUI->>AdminUI: Smoothly update live bus marker on FleetMap
    end

    Driver->>DriverUI: Click "End Trip" upon reaching final stop
    DriverUI->>TripAPI: POST /api/trip/{id}/end
    TripAPI-->>DriverUI: 200 OK (Status = Completed, ActualArrivalTime = UtcNow)
```

---

## 4.4 User Interface Design

The user interface of **BusManager** was designed around clarity, low cognitive load, operational speed, and full bilingual accessibility:

1. **Consistent Design System**: Built with **Tailwind CSS v4** and **Lucide** iconography, using a clean neutral palette (`stone-50` backgrounds, `white` elevated cards with `rounded-2xl` borders) paired with semantic status colors: **Indigo** for primary navigation and routes, **Emerald** for active/in-progress states and start stops, **Amber** for scheduled/warning states, **Sky** for driver telemetry, and **Rose** for drop points and destructive actions.
2. **Bilingual RTL & LTR Layout Engine**: Managed through `LanguageContext`, allowing instant one-click switching between **Arabic (`dir="rtl"`)** and **English (`dir="ltr"`)**. Directional icons, table alignments (`text-left rtl:text-right`), paddings, and form controls automatically mirror across languages.
3. **Interactive Map-First UX**:
   * **Stop Coordinate Picker (`LocationPickerMap.jsx`)**: Replaces error-prone manual coordinate typing inside `StopModal` with a crosshair interactive map where admins click or drag a pin to capture exact 6-decimal latitude/longitude coordinates.
   * **Route & Stop Sequence Visualization (`RouteMapModal.jsx`)**: Clicking any route row opens a split-view modal displaying the street-snapped route line, color-coded numbered stop pins (`1, 2, 3...`), and an interactive stop sequence timeline sidebar with estimated minutes (`+15 min`).
   * **Driver Operational Cockpit (`DriverPage.jsx` & `DriverRouteMap.jsx`)**: Combines a live GPS transmission status bar, an interactive route navigation map showing the driver's pulsing bus marker alongside numbered stops and a live **"Nearest Stop"** badge, and one-tap **Start Trip / End Trip** action buttons.

---

## 4.5 System Implementation

### 4.5.1 Development Environment

The system was developed and tested using the following software stack and tooling:

| Category | Technology / Tool | Version / Details |
| :--- | :--- | :--- |
| **Operating System** | Fedora Linux (Workstation) | Linux x86_64 |
| **Backend Runtime & Framework** | .NET SDK & ASP.NET Core Web API | .NET 10.0 |
| **ORM & Database** | Entity Framework Core + Microsoft SQL Server | EF Core 10.0.11 |
| **Real-Time Communication** | ASP.NET Core SignalR + `@microsoft/signalr` | v10.0.11 (WebSockets) |
| **Authentication & Hashing** | `JwtBearer` + ASP.NET Identity Core + `BCrypt.Net-Next` | JWT (HMAC-SHA256), BCrypt v4.2.0 |
| **Frontend Framework & Build Tool** | React + Vite | React 19.2.8, Vite 8.2.2 |
| **Routing & Styling** | React Router DOM + Tailwind CSS | React Router 7.18.3, Tailwind CSS 4.3.3 |
| **Geospatial & Mapping Engine** | MapLibre GL JS + `react-map-gl` + OSRM API | MapLibre GL 6.15.0, `react-map-gl` 8.1.3 |
| **IDE & Version Control** | Visual Studio Code / Antigravity IDE + Git | Git, Swagger UI (`Swashbuckle` 10.2.3) |

---

### 4.5.2 Implementation of Main Modules

1. **Generic Repository & Unit of Work (`Repository.cs`, `UnitOfWork.cs`)**:
   * `Repository<T>` implements `GetAll()` using `.AsNoTracking()` by default to maximize read performance on dashboard lists and avoid unnecessary EF Core Change Tracker memory overhead, while `Get()` supports optional eager loading via comma-separated navigation paths (e.g., `"BusDriver, BusDriver.Driver, BusDriver.Bus, Route, ServiceCalendar"`).
   * `UnitOfWork` aggregates all nine domain repositories over a single scoped `ApplicationDbContext` instance so multi-entity operations (such as auto-creating `BusDriver` assignments while generating daily `Trip` records) commit atomically.

2. **JWT Authentication, Refresh Rotation, & Rate Limiting (`Program.cs`, `AuthService.cs`)**:
   * `Program.cs` configures `AddIdentityCore<User>()` with `JwtBearerDefaults.AuthenticationScheme` (`ClockSkew = TimeSpan.Zero`) and attaches a custom `OnMessageReceived` hook that extracts `?access_token=` from query strings exclusively for `/trackingHub` WebSocket handshakes.
   * Login and refresh endpoints are protected by the `"AuthLimit"` `FixedWindowRateLimiter` (maximum 5 attempts per minute per IP address, returning `429 Too Many Requests` on abuse).
   * Refresh tokens are generated using 64 cryptographically random bytes (`RandomNumberGenerator`) and stored only as BCrypt hashes (`RefreshTokenHash`), preventing token theft even if database records were exposed.

3. **Real-Time SignalR Hub (`TrackingHub.cs`)**:
   * Protected with `[Authorize]` at the hub class level.
   * Enforces strict server-side role checks (`Context.User?.IsInRole("Admin")` in `JoinAdminGroup` and `Context.User?.IsInRole("Driver")` in `SendBusLocation`), ensuring GPS telemetry is only accepted from authenticated drivers and only broadcast to authenticated administrators in the `"Admins"` group.

4. **Reusable Frontend Hooks & Service Factory (`apiClient.js`, `useCrudTab.js`, `useTableSearch.js`)**:
   * `createCrudService(routes)` generates standardized `getAll`, `getById`, `create`, `update`, and `remove` methods for domain services, eliminating repetitive boilerplate.
   * `useCrudTab` abstracts modal open/edit/close state, delete confirmations, and post-save list refreshing across all seven administrative tabs.
   * Dedicated form hooks (`src/hooks/forms/use*Form.js`) isolate form state, input validation, and API submission away from JSX components.

---

### 4.5.3 Algorithms / Models Used

#### 1. Haversine Great-Circle Distance Algorithm (Real-Time Nearest-Stop Detection)
In `useDriverRouteMap.js`, whenever the driver's browser captures an updated GPS coordinate $(\phi_1, \lambda_1)$, the system computes the spherical surface distance $d$ (in meters) to every stop $(\phi_2, \lambda_2)$ along the active route using the **Haversine formula**:

$$a = \sin^2\left(\frac{\Delta\phi}{2}\right) + \cos(\phi_1)\cdot\cos(\phi_2)\cdot\sin^2\left(\frac{\Delta\lambda}{2}\right)$$

$$c = 2 \cdot \operatorname{atan2}\left(\sqrt{a}, \sqrt{1 - a}\right), \quad d = R \cdot c$$

where $R = 6,371,000\text{ m}$ is the mean radius of the Earth and angles are converted to radians. The stop yielding $\min(d)$ is dynamically highlighted on both the driver's live map and sequence timeline as the **Nearest Stop**.

#### 2. Spatial-Temporal GPS Throttling & Heartbeat Filtering
Continuously firing WebSocket packets on every raw OS geolocation callback drains mobile battery and floods server bandwidth with redundant stationary coordinates. In `useDriverLocationSender.js`, an adaptive filter evaluates each incoming position against the last transmitted state $(lat_{last}, lng_{last}, t_{last})$:
* **Initial Fix**: Transmit immediately if $lat_{last} = \text{null}$.
* **Significant Movement**: Transmit if $\Delta t \ge 5\text{ s}$ **and** $(|lat - lat_{last}| > 0.00003^\circ \lor |lng - lng_{last}| > 0.00003^\circ)$, which corresponds to a physical displacement of approximately $3.3\text{ meters}$.
* **Periodic Heartbeat**: Transmit if $\Delta t \ge 15\text{ s}$ regardless of movement, confirming to administrators that a stopped bus is still online.

#### 3. Idempotent Calendar-to-Trip Schedule Generation Algorithm
Implemented in `ServiceCalendarService.GenerateTripsForDateAsync(calendarId, targetDate)`:
1. **Calendar Rule Evaluation**: Verifies `calendar.IsActive`, `StartDate <= targetDay <= EndDate`, and matches `targetDay.DayOfWeek` against the 7 day-of-week flags (`Sunday`..`Saturday`).
2. **Bulk Preloading ($O(1)$ Query Count)**: Preloads existing `BusDriver` assignments and `Trip` records for `[targetDay, targetDay + 1 day)` in two bulk queries prior to iteration, preventing $N+1$ SQL round-trips.
3. **Overnight Time-Span Resolution**: Combines `targetDay + DepartureTime`; if `ArrivalTime < DepartureTime` (trips crossing midnight), shifts `ArrivalTime` to `targetDay.AddDays(1)`.
4. **Idempotency & Attendance Auto-Provisioning**: Skips any template slot whose `(RouteId, Direction, ScheduledStartTime, DriverId, BusId)` tuple already exists on `targetDay`. If the required `(DriverId, BusId)` pair lacks a `BusDriver` attendance record for `targetDay`, one is instantiated and cached in memory so subsequent trips by the same crew reuse the same `BusDriverId` within a single atomic `SaveChanges()` commit.

#### 4. Street-Level OSRM Polyline Routing with Graceful Fallback & Dynamic Bounding-Box Framing
In `useRouteMapModal.js` and `useDriverRouteMap.js`:
* Ordered route stops $(S_1, S_2, \dots, S_n)$ sorted by `SequenceOrder` are formatted into a coordinate query `lng1,lat1;lng2,lat2;...` and requested from the OSRM driving endpoint (`overview=full&geometries=geojson`) to render realistic road-following curves. If offline or unreachable, the algorithm falls back seamlessly to a direct GeoJSON `LineString` connecting the stop coordinates.
* A bounding box $[(\min\lambda, \min\phi), (\max\lambda, \max\phi)]$ is computed across all stops on the route and passed to MapLibre's `fitBounds()` with 55px padding so routes of any geographic scale frame automatically on screen.

---

## 4.6 Screenshots of the Implemented System

> **Note for Final Report Assembly**: Insert the captured application screenshots in the placeholders below when exporting the final document.

* **Figure 4.1: Bilingual Login Interface** — *Displays the authentication page with role-aware redirection and instant Arabic/English toggle.*
  `[Insert Screenshot: LoginPage.jsx (English LTR & Arabic RTL)]`

* **Figure 4.2: Administrator Live Fleet Map** — *Shows real-time active bus markers streaming over SignalR alongside color-coded pickup (purple) and drop-off (red) stop points in Irbid.*
  `[Insert Screenshot: AdminPage.jsx — Live Map Tab]`

* **Figure 4.3: Interactive Map Stop-Point Picker Modal** — *Illustrates creating/editing a stop point by clicking or dragging a pin directly on the MapLibre canvas.*
  `[Insert Screenshot: StopModal.jsx with LocationPickerMap]`

* **Figure 4.4: Route & Ordered Stop Sequence Visualization Popup** — *Shows the street-snapped indigo route polyline, numbered Start/Intermediate/End stop markers, and the interactive stop sequence timeline with estimated travel minutes.*
  `[Insert Screenshot: RouteMapModal.jsx]`

* **Figure 4.5: Service Calendars & Recurring Trip Templates Management** — *Displays semester calendars with active day-of-week pills (`Sun`–`Thu`) and the recurring time-slot configuration modal.*
  `[Insert Screenshot: CalendarsTab.jsx & CalendarTemplatesModal.jsx]`

* **Figure 4.6: One-Click Daily Trip Generation Modal** — *Shows generating a full day's scheduled trips and driver-bus assignments from an active service calendar.*
  `[Insert Screenshot: GenerateTripsModal.jsx & TripsTab.jsx]`

* **Figure 4.7: Daily Driver Attendance & Bus Assignment Dashboard** — *Displays attendance KPI cards (Total Drivers, Present, Absent, Buses in Service, Attendance Rate) and daily check-in records.*
  `[Insert Screenshot: BusDriverPage.jsx]`

* **Figure 4.8: Driver Operational Cockpit & Live Route Navigation Map** — *Shows the driver's live GPS bus marker on the active route, real-time Nearest Stop badge, and Start/End Trip lifecycle buttons.*
  `[Insert Screenshot: DriverPage.jsx with DriverRouteMap]`

* **Figure 4.9: Full Arabic (RTL) Localized Interface** — *Demonstrates complete Right-to-Left layout mirroring across navigation, tables, and modals.*
  `[Insert Screenshot: Admin Panel in Arabic RTL Mode]`

---

## 4.7 Summary

This chapter presented the architectural blueprint, database design, and concrete implementation of **BusManager**. By combining a four-layer **Clean Architecture** in ASP.NET Core 10.0 with a modular **Custom-Hook React SPA**, the system achieves high maintainability, strict Role-Based Access Control, and clear separation between UI presentation and business logic. The normalized SQL Server database models both real-time daily operations (`BusDrivers`, `Trips`) and GTFS-inspired recurring schedules (`ServiceCalendars`, `CalendarTripTemplates`), while SignalR WebSockets, MapLibre GL, OSRM street routing, and the Haversine spatial algorithm deliver hardware-free live bus tracking and driver route guidance. The next chapter evaluates the completed system through functional test cases, performance and usability discussion, and future work recommendations.
