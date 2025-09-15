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
  +double airflowFactor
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
