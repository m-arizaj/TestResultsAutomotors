using Microsoft.AspNetCore.Mvc;
using MotorControl.Domain;

namespace MotorControl.Gateway.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MotorController : ControllerBase
{
    private readonly IMotorSimulator _motor;
    public MotorController(IMotorSimulator motor) => _motor = motor;

    [HttpPost("speed")]
    public ActionResult<MotorStatus> SetSpeed([FromBody] SetSpeedRequest body)
    {
        _motor.SetSpeed(body.SpeedKph);
        return Ok(_motor.GetStatus());
    }

    [HttpPost("mode")]
    public ActionResult<MotorStatus> SetMode(
        [FromBody] SetModeRequest? body,
        [FromQuery] MotorMode? mode)
    {
        var desired = body?.Mode ?? mode ?? _motor.GetStatus().Mode;
        _motor.SetMode(desired);
        return Ok(_motor.GetStatus());
    }

    [HttpGet("status")]
    public ActionResult<MotorStatus> GetStatus() => Ok(_motor.GetStatus());

    [HttpPost("stop")]
    public ActionResult<MotorStatus> Stop()
    {
        _motor.EmergencyStop();
        return Ok(_motor.GetStatus());
    }
}

public record SetModeRequest(MotorMode Mode);