namespace EtlService.UnitTests.Services;

using EtlService.Application.Models;
using EtlService.Application.Services;
using EtlService.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using FluentAssertions;

public class ErrorExtractorServiceTests
{
    private readonly ErrorExtractorService _sut;

    public ErrorExtractorServiceTests()
    {
        _sut = new ErrorExtractorService(NullLogger<ErrorExtractorService>.Instance);
    }

    [Fact]
    public void ExtractErrors_OnlyExtractsErrorEvents()
    {
        var baseTime = DateTime.UtcNow;
        var events = new[]
        {
            MakeEvent("e1", "ProductViewed", baseTime),
            MakeEvent("e2", "ApplicationError", baseTime.AddMinutes(1)),
            MakeEvent("e3", "PageViewed", baseTime.AddMinutes(2)),
            MakeEvent("e4", "PaymentError", baseTime.AddMinutes(3)),
        };
        var sessions = new List<CustomerSession>();

        var errors = _sut.ExtractErrors("store-001", DateTime.Today, events, sessions);

        errors.Should().HaveCount(2);
        errors.Select(e => e.ErrorType).Should().BeEquivalentTo(new[] { "ApplicationError", "PaymentError" });
    }

    [Fact]
    public void ExtractErrors_NoErrors_ReturnsEmpty()
    {
        var events = new[]
        {
            MakeEvent("e1", "ProductViewed", DateTime.UtcNow),
            MakeEvent("e2", "PageViewed", DateTime.UtcNow.AddMinutes(1)),
        };

        var errors = _sut.ExtractErrors("store-001", DateTime.Today, events, new List<CustomerSession>());
        errors.Should().BeEmpty();
    }

    [Fact]
    public void ExtractErrors_SetsCorrectFields()
    {
        var ts = new DateTime(2026, 5, 9, 10, 0, 0, DateTimeKind.Utc);
        var events = new[] { MakeEvent("evt-1", "ApplicationError", ts) };

        var errors = _sut.ExtractErrors("store-001", DateTime.Today, events, new List<CustomerSession>());

        errors[0].SourceEventId.Should().Be("evt-1");
        errors[0].ErrorType.Should().Be("ApplicationError");
        errors[0].StoreId.Should().Be("store-001");
        errors[0].EventTimestampUtc.Should().Be(ts);
    }

    private CosmosEvent MakeEvent(string eventId, string eventType, DateTime timestamp)
        => new()
        {
            EventId = eventId,
            StoreId = "store-001",
            UserId = "u1",
            EventType = eventType,
            EventTimestampUtc = timestamp
        };
}
