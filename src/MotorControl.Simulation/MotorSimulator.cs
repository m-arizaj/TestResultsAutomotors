using System.Diagnostics;
using MotorControl.Domain;

namespace MotorControl.Simulation;

public record MotorSimOptions(
    double MaxAccelPerTick = 1.5,
    double IdleTempC = 35.0,
    double AmbientC = 25.0,
    double TempRiseFactor = 0.006,
    double TempCoolFactor = 0.015,
    double OverheatC = 95.0
);


public class MotorSimulator : BackgroundService, IMotorSimulator
{
    private readonly object _lock = new();
    private readonly double MaxAccelPerTick;    
    private readonly double TempRiseFactor;
    private readonly double TempCoolFactor;
    private readonly double OverheatC;
    private readonly double IdleTempC;
    private double _tempC; 

    public MotorSimulator(MotorSimOptions? options = null)
    {
        var o = options ?? new MotorSimOptions();
        MaxAccelPerTick = o.MaxAccelPerTick;
        IdleTempC = o.IdleTempC;
        TempRiseFactor = o.TempRiseFactor;
        TempCoolFactor = o.TempCoolFactor;
        OverheatC = o.OverheatC;
        _tempC = IdleTempC;
    }

    private double _currentSpeed;
    private double _targetSpeed;
    private MotorMode _mode = MotorMode.Normal;
    public event Action<MotorTelemetry>? TelemetryGenerated;
    public event Action<double>? Overheated;

    public MotorStatus GetStatus()
    {
        lock (_lock)
        {
            return new MotorStatus(
                SpeedKph: _currentSpeed,
                Rpm: SpeedToRpm(_currentSpeed),
                TemperatureC: _tempC,
                Mode: _mode,
                IsOverheated: _tempC >= OverheatC
            );
        }
    }

    public void SetSpeed(int speedKph)
    {
        if (speedKph < 0) speedKph = 0;
        lock (_lock) _targetSpeed = speedKph;
    }

    public void SetMode(MotorMode mode)
    {
        lock (_lock) _mode = mode;
    }

    public void EmergencyStop()
    {
        lock (_lock)
        {
            _targetSpeed = 0;
            _currentSpeed = 0;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var tick = TimeSpan.FromMilliseconds(100);
        var telemetryEvery = TimeSpan.FromSeconds(2.5);
        var sw = Stopwatch.StartNew();

        while (!ct.IsCancellationRequested)
        {
            PhysicsStep();

            if (sw.Elapsed >= telemetryEvery)
            {
                var t = BuildTelemetry();
                TelemetryGenerated?.Invoke(t);

                if (t.IsOverheated)
                {
                    Overheated?.Invoke(t.TemperatureC);
                    EmergencyStop(); 
                }
                sw.Restart();
            }
            await Task.Delay(tick, ct);
        }
    }

    private void PhysicsStep()
    {
        lock (_lock)
        {
            var delta = _targetSpeed - _currentSpeed;
            var step = Math.Clamp(delta, -MaxAccelPerTick, MaxAccelPerTick);

            var modeFactor = _mode switch
            {
                MotorMode.Eco    => 0.7,
                MotorMode.Normal => 1.0,
                MotorMode.Sport  => 1.3,
                _ => 1.0
            };

            _currentSpeed = Math.Max(0, _currentSpeed + step * modeFactor);

            var heat = _currentSpeed * TempRiseFactor * modeFactor;
            var cool = TempCoolFactor * Math.Max(0, (_tempC - IdleTempC));
            _tempC = Math.Max(IdleTempC, _tempC + heat - cool);
        }
    }

    private static double SpeedToRpm(double kph) => kph * 25.0;

    private MotorTelemetry BuildTelemetry()
    {
        var s = GetStatus();
        return new MotorTelemetry(
            Timestamp: DateTimeOffset.UtcNow,
            SpeedKph: Math.Round(s.SpeedKph, 1),
            Rpm: Math.Round(s.Rpm, 0) ,
            TemperatureC: s.TemperatureC,
            Mode: s.Mode,
            IsOverheated: s.IsOverheated
        );
    }
}
