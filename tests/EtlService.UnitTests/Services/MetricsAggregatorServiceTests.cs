namespace EtlService.UnitTests.Services;

using EtlService.Application.Services;
using EtlService.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using FluentAssertions;

public class MetricsAggregatorServiceTests
{
    private readonly MetricsAggregatorService _sut;

    public MetricsAggregatorServiceTests()
    {
        _sut = new MetricsAggregatorService(NullLogger<MetricsAggregatorService>.Instance);
    }

    [Fact]
    public void Aggregate_EmptySessions_ReturnsZeroMetrics()
    {
        var result = _sut.Aggregate("store-001", DateTime.Today, new List<CustomerSession>());
        result.TotalSessions.Should().Be(0);
        result.UniqueUsers.Should().Be(0);
        result.ConversionRate.Should().Be(0);
    }

    [Fact]
    public void Aggregate_ConversionRate_CalculatedCorrectly()
    {
        var sessions = new List<CustomerSession>
        {
            MakeSession("s1", "u1", hasPurchase: true),
            MakeSession("s2", "u2", hasPurchase: false),
            MakeSession("s3", "u3", hasPurchase: false),
            MakeSession("s4", "u4", hasPurchase: true),
        };

        var result = _sut.Aggregate("store-001", DateTime.Today, sessions);

        result.TotalSessions.Should().Be(4);
        result.TotalPurchases.Should().Be(2);
        result.ConversionRate.Should().Be(50.0);
    }

    [Fact]
    public void Aggregate_ErrorRate_CalculatedCorrectly()
    {
        var sessions = new List<CustomerSession>
        {
            MakeSession("s1", "u1", hasError: true),
            MakeSession("s2", "u2", hasError: false),
        };

        var result = _sut.Aggregate("store-001", DateTime.Today, sessions);
        result.ErrorRate.Should().Be(50.0);
    }

    [Fact]
    public void Aggregate_AverageSessionDuration_CalculatedCorrectly()
    {
        var sessions = new List<CustomerSession>
        {
            MakeSession("s1", "u1", durationSeconds: 100),
            MakeSession("s2", "u2", durationSeconds: 200),
        };

        var result = _sut.Aggregate("store-001", DateTime.Today, sessions);
        result.AverageSessionDurationSeconds.Should().Be(150.0);
    }

    [Fact]
    public void Aggregate_UniqueUsers_CountsDistinctUsers()
    {
        var sessions = new List<CustomerSession>
        {
            MakeSession("s1", "u1"),
            MakeSession("s2", "u1"), // same user, different session
            MakeSession("s3", "u2"),
        };

        var result = _sut.Aggregate("store-001", DateTime.Today, sessions);
        result.UniqueUsers.Should().Be(2);
    }

    private CustomerSession MakeSession(
        string sessionId,
        string userId,
        bool hasPurchase = false,
        bool hasError = false,
        int durationSeconds = 120)
        => new()
        {
            SessionId = sessionId,
            StoreId = "store-001",
            UserId = userId,
            SessionStartUtc = DateTime.UtcNow,
            SessionEndUtc = DateTime.UtcNow.AddSeconds(durationSeconds),
            DurationSeconds = durationSeconds,
            HasPurchase = hasPurchase,
            HasError = hasError,
            BusinessDate = DateTime.Today
        };
}
