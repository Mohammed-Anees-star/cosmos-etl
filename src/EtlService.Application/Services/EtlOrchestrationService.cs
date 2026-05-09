namespace EtlService.Application.Services;

using EtlService.Application.Interfaces;
using EtlService.Application.Models;
using EtlService.Domain.Entities;
using EtlService.Domain.Enums;
using Microsoft.Extensions.Logging;

public class EtlOrchestrationService
{
    private readonly ICosmosEventReader _eventReader;
    private readonly ISessionRepository _sessionRepo;
    private readonly IErrorRepository _errorRepo;
    private readonly IMetricsRepository _metricsRepo;
    private readonly IProcessingAuditRepository _auditRepo;
    private readonly SessionBuilderService _sessionBuilder;
    private readonly ErrorExtractorService _errorExtractor;
    private readonly MetricsAggregatorService _metricsAggregator;
    private readonly ILogger<EtlOrchestrationService> _logger;

    public EtlOrchestrationService(
        ICosmosEventReader eventReader,
        ISessionRepository sessionRepo,
        IErrorRepository errorRepo,
        IMetricsRepository metricsRepo,
        IProcessingAuditRepository auditRepo,
        SessionBuilderService sessionBuilder,
        ErrorExtractorService errorExtractor,
        MetricsAggregatorService metricsAggregator,
        ILogger<EtlOrchestrationService> logger)
    {
        _eventReader = eventReader;
        _sessionRepo = sessionRepo;
        _errorRepo = errorRepo;
        _metricsRepo = metricsRepo;
        _auditRepo = auditRepo;
        _sessionBuilder = sessionBuilder;
        _errorExtractor = errorExtractor;
        _metricsAggregator = metricsAggregator;
        _logger = logger;
    }

    public async Task ProcessStoreAsync(ProcessingRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Starting ETL processing for store {StoreId} on {BusinessDate:yyyy-MM-dd} (ForceReprocess={Force})",
            request.StoreId, request.BusinessDate, request.ForceReprocess);

        var audit = new ProcessingAuditLog
        {
            StoreId = request.StoreId,
            BusinessDate = request.BusinessDate,
            Status = ProcessingStatus.Running.ToString(),
            StartedAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow
        };

        audit = await _auditRepo.CreateAuditLogAsync(audit, cancellationToken);

        try
        {
            // Idempotency: clean existing data for this store/date before reprocessing
            _logger.LogInformation("Clearing existing data for store {StoreId} / {BusinessDate:yyyy-MM-dd}", request.StoreId, request.BusinessDate);
            await _sessionRepo.DeleteSessionsByStoreAndDateAsync(request.StoreId, request.BusinessDate, cancellationToken);
            await _errorRepo.DeleteErrorsByStoreAndDateAsync(request.StoreId, request.BusinessDate, cancellationToken);

            // Step 1: Read events from Cosmos DB
            var events = new List<Models.CosmosEvent>();
            await foreach (var e in _eventReader.ReadEventsByStoreAndDateAsync(request.StoreId, request.BusinessDate, cancellationToken))
                events.Add(e);

            audit.EventsRead = events.Count;
            _logger.LogInformation("Read {EventCount} events from Cosmos DB", events.Count);

            // Step 2: Build sessions
            var sessions = _sessionBuilder.BuildSessions(request.StoreId, request.BusinessDate, events);
            await _sessionRepo.UpsertSessionsAsync(sessions, cancellationToken);
            audit.SessionsCreated = sessions.Count;

            // Step 3: Extract errors
            var errors = _errorExtractor.ExtractErrors(request.StoreId, request.BusinessDate, events, sessions);
            await _errorRepo.InsertErrorsAsync(errors, cancellationToken);
            audit.ErrorsExtracted = errors.Count;

            // Step 4: Aggregate metrics
            var metrics = _metricsAggregator.Aggregate(request.StoreId, request.BusinessDate, sessions);
            await _metricsRepo.UpsertDailyMetricsAsync(metrics, cancellationToken);

            // Update audit
            audit.Status = ProcessingStatus.Completed.ToString();
            audit.CompletedAtUtc = DateTime.UtcNow;
            await _auditRepo.UpdateAuditLogAsync(audit, cancellationToken);

            _logger.LogInformation(
                "Completed ETL for store {StoreId} on {BusinessDate:yyyy-MM-dd}: {Sessions} sessions, {Errors} errors",
                request.StoreId, request.BusinessDate, sessions.Count, errors.Count);
        }
        catch (Exception ex)
        {
            audit.Status = ProcessingStatus.Failed.ToString();
            audit.ErrorMessage = ex.Message;
            audit.CompletedAtUtc = DateTime.UtcNow;
            await _auditRepo.UpdateAuditLogAsync(audit, cancellationToken);
            _logger.LogError(ex, "ETL processing failed for store {StoreId} on {BusinessDate:yyyy-MM-dd}", request.StoreId, request.BusinessDate);
            throw;
        }
    }
}
