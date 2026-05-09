namespace EtlService.Application.Services;

using EtlService.Application.Models;
using EtlService.Domain.Entities;
using Microsoft.Extensions.Logging;

public class ErrorExtractorService
{
    private static readonly HashSet<string> ErrorEventTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Error", "ApplicationError", "PaymentError", "CheckoutError", "NetworkError", "TimeoutError"
    };

    private readonly ILogger<ErrorExtractorService> _logger;

    public ErrorExtractorService(ILogger<ErrorExtractorService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<SessionError> ExtractErrors(
        string storeId,
        DateTime businessDate,
        IEnumerable<CosmosEvent> events,
        IReadOnlyList<CustomerSession> sessions)
    {
        var sessionLookup = BuildSessionLookup(sessions);
        var errorEvents = events.Where(IsErrorEvent).ToList();

        var errors = errorEvents.Select(e => new SessionError
        {
            SessionId = FindSessionId(e, sessionLookup),
            StoreId = storeId,
            ErrorType = e.EventType,
            ErrorMessage = e.Properties != null && e.Properties.TryGetValue("errorMessage", out var msg)
                ? msg?.ToString() : null,
            SourceEventId = e.EventId,
            EventTimestampUtc = e.EventTimestampUtc,
            BusinessDate = businessDate,
            CreatedAtUtc = DateTime.UtcNow
        }).ToList();

        _logger.LogInformation(
            "Extracted {ErrorCount} errors for store {StoreId} on {BusinessDate:yyyy-MM-dd}",
            errors.Count, storeId, businessDate);

        return errors;
    }

    private bool IsErrorEvent(CosmosEvent e)
    {
        return ErrorEventTypes.Contains(e.EventType) ||
               e.EventType.EndsWith("Error", StringComparison.OrdinalIgnoreCase);
    }

    private Dictionary<string, List<CustomerSession>> BuildSessionLookup(IReadOnlyList<CustomerSession> sessions)
    {
        return sessions
            .GroupBy(s => s.UserId ?? "unknown")
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    private string FindSessionId(CosmosEvent e, Dictionary<string, List<CustomerSession>> sessionLookup)
    {
        var key = e.UserId ?? "unknown";
        if (sessionLookup.TryGetValue(key, out var userSessions))
        {
            var match = userSessions.FirstOrDefault(s =>
                e.EventTimestampUtc >= s.SessionStartUtc &&
                e.EventTimestampUtc <= s.SessionEndUtc);
            if (match != null) return match.SessionId;
        }
        return "unmatched";
    }
}
