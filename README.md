# Technical Documentation

This document consolidates setup instructions, API documentation, thought process, and patterns/practices used in the TRA-EV Motor Control project.

---

## 1. README (Setup and Installation Instructions)

### Project Overview
TRA-EV Motor Control is an electric motor simulator with:
- **Backend**: ASP.NET Core Web API with SignalR for real-time telemetry.
- **Simulation**: BackgroundService that simulates motor physics and thermal behavior.
- **Frontend**: React + Vite + TypeScript dashboard.
- **Tests**: xUnit integration and simulation tests.

### Project Structure
```
src/
  MotorControl.Domain/        # Models and contracts (MotorStatus, MotorMode, DTOs)
  MotorControl.Simulation/    # MotorSimulator (IMotorSimulator, BackgroundService, options)
  MotorControl.Gateway/       # ASP.NET Core API + SignalR (Controllers, TelemetryHub)
web/
  dashboard/                  # Vite + React + TypeScript (SignalR client, UI)
tests/
  MotorControl.Tests/         # xUnit: simulation and API tests
```

### Requirements
- .NET SDK **9.0**
- Node.js **18+** (20 recommended)
- npm / pnpm / yarn

### Running in Development

#### Backend
```bash
dotnet restore
dotnet run --project src/MotorControl.Gateway
# Example: Now listening on http://localhost:5093
```

#### Frontend
```bash
cd web/dashboard
cp .env.local   # or create manually
# .env.local must contain: VITE_API_URL=http://localhost:5093
npm install
npm run dev
```

Open `http://localhost:5173`.  
Swagger UI is available at `http://localhost:5093/swagger`.


### Running Tests
```bash
dotnet test
```

### Common Issues
- **HTTP vs HTTPS**: Use the same scheme for backend and frontend. For dev, prefer HTTP on both.
- **React StrictMode**: SignalR may connect twice, use a singleton connection.
- **415 Unsupported Media Type**: Always send `Content-Type: application/json` when posting a body.
- **Enums as numbers**: Add `JsonStringEnumConverter` to ensure enums are serialized as strings.

---

## 2. API Documentation

### Base URL (development)
`http://localhost:5093`

### Models

#### MotorStatus
```json
{
  "speedKph": 72.5,
  "rpm": 2300,
  "temperatureC": 58.2,
  "mode": "Sport",
  "isOverheated": false,
  "timestamp": "2025-09-14T21:30:00.000Z"
}
```

#### SetSpeedRequest
```json
{ "speedKph": 80 }
```

#### SetModeRequest
```json
{ "mode": "Eco" }
```

### Endpoints

#### GET /api/motor/status
- Returns current motor status.
- **200 OK** → `MotorStatus`

#### POST /api/motor/speed
- Body: `SetSpeedRequest`
- **200 OK** → updated `MotorStatus`

#### POST /api/motor/mode
- Body: `SetModeRequest` **or** query parameter `mode`
- **200 OK** → updated `MotorStatus`

#### POST /api/motor/stop
- Emergency stop → sets speed to 0
- **200 OK** → updated `MotorStatus`

### SignalR – `/hubs/telemetry`
- **telemetry**: periodic stream of `MotorStatus`
- **overheat**: `{ "temperatureC": <double> }` when overheating occurs

---

## 3. Thought Process (Design Decisions and Trade-offs)

### Architecture
- **Layer separation**:
  - **Domain**: contracts/models (pure, no infrastructure dependencies).
  - **Simulation**: `MotorSimulator` as a `BackgroundService` implementing `IMotorSimulator`.
  - **Gateway**: ASP.NET Core API + SignalR hub.
  - **Frontend**: React + Vite dashboard.
- **Dependency Injection**: Simulator registered as Singleton and reused across API and SignalR.
- **SignalR**: chosen for real-time telemetry and overheat events.

### Thermal Model
- Heating proportional to speed * mode factor.
- Cooling by radiation (difference with ambient).
- Overheat threshold triggers automatic emergency stop.

### Frontend
- SignalR client implemented as singleton to avoid multiple connections.
- Controls for speed and mode interact directly with REST endpoints.
- Telemetry updates lock UI state to prevent "snap back".

### Testing
- **WebApplicationFactory** used for in-memory API tests.
- **xUnit** and **FluentAssertions** for simulation/event validation.
- **MotorSimOptions** to configure deterministic overheating in tests.

### Trade-offs
- Physics simplified to prioritize determinism and stability.
- HTTP preferred over HTTPS in dev for simplicity.

---

## 4. Patterns and Practices

- **Dependency Injection** for controllers and hubs.
- **BackgroundService** for continuous motor simulation.
- **Singleton shared state**: only one simulator instance across the app.
- **Options pattern**: `MotorSimOptions` for configurable physics and testing.
- **Record types**: immutable DTOs (`MotorStatus`, `SetSpeedRequest`, `SetModeRequest`).
- **JsonStringEnumConverter**: ensures enums are serialized as strings for web clients.
- **CORS policy**: explicit dev setup.
- **Testing patterns**:
  - `TaskCompletionSource` for event-based testing.
  - `WebApplicationFactory` for integration tests.
- **Resilience**:
  - SignalR auto-reconnect.
  - Emergency stop is idempotent and safe.

## 5. UML Class Diagram

```mermaid
classDiagram
direction LR

class MotorMode {
  <<enumeration>>
  Eco
  Normal
  Sport
}

class MotorStatus {
  +double speedKph
  +double rpm
  +double temperatureC
  +MotorMode mode
  +bool isOverheated
  +DateTime timestamp
}

class SetSpeedRequest {
  +double speedKph
}

class SetModeRequest {
  +MotorMode mode
}

class MotorSimOptions {
  +double maxAccelPerTick
  +double idleTempC
  +double ambientC
  +double tempRiseFactor
  +double tempCoolFactor
  +double overheatC
}

class IMotorSimulator {
  <<interface>>
  +StartAsync(ct)
  +StopAsync(ct)
  +SetSpeed(speedKph)
  +SetMode(mode)
  +EmergencyStop()
  +GetStatus() MotorStatus
}

class MotorSimulator {
  -double _currentSpeed
  -double _targetSpeed
  -double _tempC
  -MotorMode _mode
  +MotorSimulator(options)
  +GetStatus() MotorStatus
  +SetSpeed(speedKph)
  +SetMode(mode)
  +EmergencyStop()
}

class MotorController {
  +getStatus() MotorStatus
  +setSpeed(req : SetSpeedRequest) MotorStatus
  +setMode(req : SetModeRequest) MotorStatus
  +stop() MotorStatus
}

class TelemetryHub {
  +telemetry() MotorStatus
  +overheat(temperatureC : double) void
}

class Program {
  +configureServices()
  +mapControllers()
  +mapHub()
  +useCors()
}

class VehicleComputer {
  +fetchApi()
  +signalRClient()
  +ui()
}

IMotorSimulator <|.. MotorSimulator
Program *-- MotorSimulator : singleton
MotorController o--> IMotorSimulator : uses
TelemetryHub o--> IMotorSimulator : uses
VehicleComputer --> MotorController : HTTP
VehicleComputer --> TelemetryHub : SignalR
```
