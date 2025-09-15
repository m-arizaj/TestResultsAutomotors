using MotorControl.Domain;
using MotorControl.Gateway.Hubs;
using MotorControl.Simulation;
using Microsoft.AspNetCore.SignalR;
using System.Text.Json.Serialization;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR()
    .AddJsonProtocol(o =>
        o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<MotorSimulator>();
builder.Services.AddSingleton<IMotorSimulator>(sp => sp.GetRequiredService<MotorSimulator>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<MotorSimulator>());
const string DevCors = "DevCors";
builder.Services.AddCors(o => o.AddPolicy(DevCors, p =>
    p.WithOrigins("http://localhost:5173")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

var app = builder.Build();

app.UseCors(DevCors);

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHub<TelemetryHub>("/hubs/telemetry");

var sim = (MotorSimulator)app.Services.GetRequiredService<IMotorSimulator>();
var hub = app.Services.GetRequiredService<IHubContext<TelemetryHub>>();

sim.TelemetryGenerated += t =>
{
    _ = hub.Clients.All.SendAsync("telemetry", t);
};

sim.Overheated += tempC =>
{
    _ = hub.Clients.All.SendAsync("overheat", new { TemperatureC = tempC });
};

app.Run();

public partial class Program { }