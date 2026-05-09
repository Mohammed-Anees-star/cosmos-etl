namespace EtlService.IntegrationTests;

using EtlService.Application.Models;
using EtlService.Application.Services;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using Xunit;

public class SessionIdempotencyTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public SessionIdempotencyTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task BuildAndSave_RunTwice_DoesNotDuplicateSessions()
    {
        using var scope1 = _factory.Services.CreateScope();
        var builder1 = scope1.ServiceProvider.GetRequiredService<SessionBuilderService>();
        var sessionRepo1 = scope1.ServiceProvider.GetRequiredService<EtlService.Application.Interfaces.ISessionRepository>();

        var businessDate = new DateTime(2026, 5, 9);
        var storeId = $"idm-{Guid.NewGuid():N}"[..15];

        var events = GenerateTestEvents(storeId, businessDate.Date.AddHours(10), 5);

        // First run
        var sessions1 = builder1.BuildSessions(storeId, businessDate, events);
        await sessionRepo1.UpsertSessionsAsync(sessions1, CancellationToken.None);

        // Second run (idempotency: delete + re-insert)
        using var scope2 = _factory.Services.CreateScope();
        var builder2 = scope2.ServiceProvider.GetRequiredService<SessionBuilderService>();
        var sessionRepo2 = scope2.ServiceProvider.GetRequiredService<EtlService.Application.Interfaces.ISessionRepository>();
        var db2 = scope2.ServiceProvider.GetRequiredService<EtlDbContext>();

        await sessionRepo2.DeleteSessionsByStoreAndDateAsync(storeId, businessDate, CancellationToken.None);
        var sessions2 = builder2.BuildSessions(storeId, businessDate, events);
        await sessionRepo2.UpsertSessionsAsync(sessions2, CancellationToken.None);

        var count = await db2.Sessions.CountAsync(s => s.StoreId == storeId && s.BusinessDate == businessDate.Date);
        count.Should().Be(sessions1.Count);
    }

    private List<CosmosEvent> GenerateTestEvents(string storeId, DateTime baseTime, int count)
    {
        return Enumerable.Range(0, count).Select(i => new CosmosEvent
        {
            EventId = $"evt-{i}",
            StoreId = storeId,
            UserId = $"user-{i % 2}",
            DeviceId = $"dev-{i}",
            EventType = "PageViewed",
            EventTimestampUtc = baseTime.AddMinutes(i * 5)
        }).ToList();
    }
}
