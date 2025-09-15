namespace MotorControl.Domain;

public enum MotorMode { Eco, Normal, Sport }

public record MotorStatus(
    double SpeedKph,
    double Rpm,
    double TemperatureC,
    MotorMode Mode,
    bool IsOverheated
);

public record SetSpeedRequest(int SpeedKph);
public record SetModeRequest(MotorMode Mode);

public record MotorTelemetry(
    DateTimeOffset Timestamp,
    double SpeedKph,
    double Rpm,
    double TemperatureC,
    MotorMode Mode,
    bool IsOverheated
);

public interface IMotorSimulator
{
    MotorStatus GetStatus();
    void SetSpeed(int speedKph);
    void SetMode(MotorMode mode);
    void EmergencyStop();
    event Action<MotorTelemetry>? TelemetryGenerated;
    event Action<double>? Overheated;
}