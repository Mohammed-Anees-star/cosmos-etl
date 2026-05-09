namespace EtlService.Application.Services;

using EtlService.Application.Models;
using EtlService.Domain.Entities;
using Microsoft.Extensions.Logging;

public class SessionBuilderService
{
    private const int SessionTimeoutMinutes = 30;
    private readonly ILogger<SessionBuilderService> _logger;

    public SessionBuilderService(ILogger<SessionBuilderService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<CustomerSession> BuildSessions(
        string storeId,
        DateTime businessDate,
        IEnumerable<CosmosEvent> events)
    {
        // Group events by userId (or deviceId if no userId), then by email for backfill
        var orderedEvents = events
            .OrderBy(e => e.EventTimestampUtc)
            .ToList();

        // Email backfill: map deviceId -> userId using email as anchor
        var deviceToUser = BuildDeviceToUserMap(orderedEvents);

        // Resolve userId for each event
        var resolvedEvents = orderedEvents.Select(e => new ResolvedEvent(
            e,
            ResolveUserId(e, deviceToUser)
        )).ToList();

        // Group by resolved userId (or deviceId as fallback)
        var byUser = resolvedEvents.GroupBy(e =>
            e.ResolvedUserId ?? e.Event.DeviceId ?? e.Event.EventId);

        var sessions = new List<CustomerSession>();

        foreach (var userGroup in byUser)
        {
            var userEvents = userGroup.OrderBy(e => e.Event.EventTimestampUtc).ToList();
            var userSessions = SplitIntoSessions(storeId, businessDate, userEvents);
            sessions.AddRange(userSessions);
        }

        _logger.LogInformation(
            "Built {SessionCount} sessions from {EventCount} events for store {StoreId} on {BusinessDate:yyyy-MM-dd}",
            sessions.Count, orderedEvents.Count, storeId, businessDate);

        return sessions;
    }

    private Dictionary<string, string> BuildDeviceToUserMap(List<CosmosEvent> events)
    {
        var map = new Dictionary<string, string>();
        // For each event that has both deviceId and userId, record the mapping
        foreach (var e in events.Where(e => e.DeviceId != null && e.UserId != null))
        {
            map[e.DeviceId!] = e.UserId!;
        }
        return map;
    }

    private string? ResolveUserId(CosmosEvent e, Dictionary<string, string> deviceToUser)
    {
        if (e.UserId != null) return e.UserId;
        if (e.DeviceId != null && deviceToUser.TryGetValue(e.DeviceId, out var userId))
            return userId;
        return null;
    }

    private List<CustomerSession> SplitIntoSessions(
        string storeId,
        DateTime businessDate,
        List<ResolvedEvent> userEvents)
    {
        var sessions = new List<CustomerSession>();
        if (!userEvents.Any()) return sessions;

        var currentBatch = new List<ResolvedEvent> { userEvents[0] };

        for (int i = 1; i < userEvents.Count; i++)
        {
            var gap = userEvents[i].Event.EventTimestampUtc - userEvents[i - 1].Event.EventTimestampUtc;
            if (gap.TotalMinutes > SessionTimeoutMinutes)
            {
                sessions.Add(CreateSession(storeId, businessDate, currentBatch));
                currentBatch = new List<ResolvedEvent>();
            }
            currentBatch.Add(userEvents[i]);
        }

        if (currentBatch.Any())
            sessions.Add(CreateSession(storeId, businessDate, currentBatch));

        return sessions;
    }

    private CustomerSession CreateSession(
        string storeId,
        DateTime businessDate,
        List<ResolvedEvent> events)
    {
        var start = events.Min(e => e.Event.EventTimestampUtc);
        var end = events.Max(e => e.Event.EventTimestampUtc);
        var devices = events.Select(e => e.Event.DeviceId).Where(d => d != null).Distinct().Count();
        var eventTypes = events.Select(e => e.Event.EventType).ToHashSet();
        var firstEvent = events.First();

        return new CustomerSession
        {
            SessionId = GenerateSessionId(storeId, firstEvent.ResolvedUserId ?? firstEvent.Event.DeviceId ?? "unknown", start),
            StoreId = storeId,
            UserId = firstEvent.ResolvedUserId,
            Email = events.Select(e => e.Event.Email).FirstOrDefault(e => e != null),
            SessionStartUtc = start,
            SessionEndUtc = end,
            DurationSeconds = (int)(end - start).TotalSeconds,
            TotalEvents = events.Count,
            DeviceCount = devices,
            HasCheckout = eventTypes.Contains("CheckoutStarted") || eventTypes.Contains("CheckoutCompleted"),
            HasPurchase = eventTypes.Contains("CheckoutCompleted"),
            HasError = eventTypes.Any(et => et.Contains("Error")),
            BusinessDate = businessDate,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private string GenerateSessionId(string storeId, string userKey, DateTime start)
    {
        var raw = $"{storeId}|{userKey}|{start:yyyyMMddHHmmss}";
        var hash = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(raw)))[..16];
        return $"sess-{hash.ToLower()}";
    }

    private record ResolvedEvent(CosmosEvent Event, string? ResolvedUserId);
}
