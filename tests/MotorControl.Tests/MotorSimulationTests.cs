using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MotorControl.Domain;
using MotorControl.Simulation;
using Xunit;

public class MotorSimulationTests
{
    [Fact]
    public async Task Speed_increases_gradually_when_target_is_higher()
    {
        var sim = new MotorSimulator();
        await sim.StartAsync(CancellationToken.None);

        var s0 = sim.GetStatus();
        sim.SetMode(MotorMode.Normal);
        sim.SetSpeed(80);

        await Task.Delay(1000); 
        var s1 = sim.GetStatus();

        s1.SpeedKph.Should().BeGreaterThan(s0.SpeedKph);
        s1.TemperatureC.Should().BeGreaterThanOrEqualTo(s0.TemperatureC);

        await sim.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task EmergencyStop_sets_speed_immediately_to_zero()
    {
        var sim = new MotorSimulator();
        await sim.StartAsync(CancellationToken.None);

        sim.SetSpeed(120);
        await Task.Delay(400);
        sim.EmergencyStop();

        var s = sim.GetStatus();
        s.SpeedKph.Should().Be(0);

        await sim.StopAsync(CancellationToken.None);
    }

    [Fact]
public async Task Overheat_raises_event_fast_with_aggressive_options()
{
    var fast = new MotorSimOptions(
        TempRiseFactor: 0.08,  
        TempCoolFactor: 0.0,    
        OverheatC: 45.0        
    );

    var sim = new MotorSimulator(fast);
    await sim.StartAsync(CancellationToken.None);

    var tcs = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
    sim.Overheated += temp => { if (!tcs.Task.IsCompleted) tcs.TrySetResult(temp); };

    sim.SetMode(MotorMode.Sport);
    sim.SetSpeed(180);

    var completed = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(6)));
    completed.Should().Be(tcs.Task, "should overheat quickly with aggressive options");

    await Task.Delay(150); 
    var s = sim.GetStatus();
    s.SpeedKph.Should().Be(0);
    s.IsOverheated.Should().BeTrue();

    await sim.StopAsync(CancellationToken.None);
}
}
