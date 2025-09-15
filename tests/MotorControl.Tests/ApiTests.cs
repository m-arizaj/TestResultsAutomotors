using System;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using MotorControl.Domain;
using Xunit;

namespace MotorControl.Tests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost")
        });
    }

    private static async Task<T> GetJsonAsync<T>(HttpClient c, string path)
    {
        using var resp = await c.GetAsync(path);
        resp.EnsureSuccessStatusCode();
        await using var s = await resp.Content.ReadAsStreamAsync();
        var data = await JsonSerializer.DeserializeAsync<T>(s, Json);
        return data!;
    }

    [Fact]
    public async Task GetStatus_returns_OK_and_payload()
    {
        var status = await GetJsonAsync<MotorStatus>(_client, "/api/motor/status");
        status.Should().NotBeNull();
        status!.TemperatureC.Should().BeGreaterThanOrEqualTo(0);
        Enum.IsDefined(typeof(MotorMode), status.Mode).Should().BeTrue();
    }

    [Fact]
    public async Task Setting_speed_then_stop_works()
    {
        var set = await _client.PostAsJsonAsync("/api/motor/speed", new SetSpeedRequest(90), Json);
        set.EnsureSuccessStatusCode();

        var status1 = await GetJsonAsync<MotorStatus>(_client, "/api/motor/status");
        status1!.SpeedKph.Should().BeGreaterThanOrEqualTo(0);

        var stop = await _client.PostAsync("/api/motor/stop", content: null);
        stop.EnsureSuccessStatusCode();

        var status2 = await GetJsonAsync<MotorStatus>(_client, "/api/motor/status");
        status2!.SpeedKph.Should().Be(0);
    }
    
    [Fact]
    public async Task Can_change_mode_with_enum_as_string()
    {
        var resp = await _client.PostAsJsonAsync(
            "/api/motor/mode",
            new SetModeRequest(MotorMode.Sport),
            Json
        );
        resp.EnsureSuccessStatusCode();

        var status = await GetJsonAsync<MotorStatus>(_client, "/api/motor/status");
        Enum.IsDefined(typeof(MotorMode), status.Mode).Should().BeTrue();
    }
}
