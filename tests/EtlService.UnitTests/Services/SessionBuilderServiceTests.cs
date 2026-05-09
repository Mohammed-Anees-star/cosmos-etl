namespace EtlService.UnitTests.Services;

using EtlService.Application.Models;
using EtlService.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using FluentAssertions;

public class SessionBuilderServiceTests
{
    private readonly SessionBuilderService _sut;

    public SessionBuilderServiceTests()
    {
        _sut = new SessionBuilderService(NullLogger<SessionBuilderService>.Instance);
    }

    [Fact]
    public void BuildSessions_SingleUser_SingleSession_WhenEventsWithin30Minutes()
    {
        var baseTime = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        var events = new[]
        {
            MakeEvent("u1", "d1", baseTime),
            MakeEvent("u1", "d1", baseTime.AddMinutes(10)),
            MakeEvent("u1", "d1", baseTime.AddMinutes(25)),
        };

        var sessions = _sut.BuildSessions("store-001", baseTime.Date, events);

        sessions.Should().HaveCount(1);
        sessions[0].TotalEvents.Should().Be(3);
        sessions[0].StoreId.Should().Be("store-001");
    }

    [Fact]
    public void BuildSessions_SingleUser_TwoSessions_WhenGapExceeds30Minutes()
    {
        var baseTime = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        var events = new[]
        {
            MakeEvent("u1", "d1", baseTime),
            MakeEvent("u1", "d1", baseTime.AddMinutes(10)),
            MakeEvent("u1", "d1", baseTime.AddMinutes(45)), // > 30 min gap
            MakeEvent("u1", "d1", baseTime.AddMinutes(55)),
        };

        var sessions = _sut.BuildSessions("store-001", baseTime.Date, events);

        sessions.Should().HaveCount(2);
    }

    [Fact]
    public void BuildSessions_MultipleUsers_SeparateSessions()
    {
        var baseTime = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        var events = new[]
        {
            MakeEvent("u1", "d1", baseTime),
            MakeEvent("u2", "d2", baseTime.AddMinutes(5)),
            MakeEvent("u1", "d1", baseTime.AddMinutes(10)),
        };

        var sessions = _sut.BuildSessions("store-001", baseTime.Date, events);

        sessions.Should().HaveCount(2);
    }

    [Fact]
    public void BuildSessions_SessionFlags_SetCorrectly()
    {
        var baseTime = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        var events = new[]
        {
            MakeEvent("u1", "d1", baseTime, "ProductViewed"),
            MakeEvent("u1", "d1", baseTime.AddMinutes(5), "CheckoutStarted"),
            MakeEvent("u1", "d1", baseTime.AddMinutes(10), "CheckoutCompleted"),
        };

        var sessions = _sut.BuildSessions("store-001", baseTime.Date, events);

        sessions.Should().HaveCount(1);
        sessions[0].HasCheckout.Should().BeTrue();
        sessions[0].HasPurchase.Should().BeTrue();
        sessions[0].HasError.Should().BeFalse();
    }

    [Fact]
    public void BuildSessions_EmptyEvents_ReturnsEmptyList()
    {
        var sessions = _sut.BuildSessions("store-001", DateTime.UtcNow.Date, Array.Empty<CosmosEvent>());
        sessions.Should().BeEmpty();
    }

    [Fact]
    public void BuildSessions_DeviceEmailBackfill_ConsolidatesUsers()
    {
        var baseTime = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        // First event: device d1 with no userId but with email
        // Second event: device d1 with userId u1
        var events = new[]
        {
            new CosmosEvent { EventId = "e1", StoreId = "store-001", DeviceId = "d1", UserId = null, Email = "a@test.com", EventType = "PageViewed", EventTimestampUtc = baseTime },
            new CosmosEvent { EventId = "e2", StoreId = "store-001", DeviceId = "d1", UserId = "u1", Email = "a@test.com", EventType = "ProductViewed", EventTimestampUtc = baseTime.AddMinutes(5) },
        };

        var sessions = _sut.BuildSessions("store-001", baseTime.Date, events);

        // Both events belong to the same user/device — should be one session
        sessions.Should().HaveCount(1);
        sessions[0].TotalEvents.Should().Be(2);
    }

    [Fact]
    public void BuildSessions_SessionDuration_CalculatedCorrectly()
    {
        var baseTime = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        var events = new[]
        {
            MakeEvent("u1", "d1", baseTime),
            MakeEvent("u1", "d1", baseTime.AddMinutes(15)),
        };

        var sessions = _sut.BuildSessions("store-001", baseTime.Date, events);

        sessions[0].DurationSeconds.Should().Be(15 * 60);
    }

    private CosmosEvent MakeEvent(string userId, string deviceId, DateTime timestamp, string eventType = "PageViewed")
        => new()
        {
            EventId = Guid.NewGuid().ToString(),
            StoreId = "store-001",
            UserId = userId,
            DeviceId = deviceId,
            EventType = eventType,
            EventTimestampUtc = timestamp
        };
}
