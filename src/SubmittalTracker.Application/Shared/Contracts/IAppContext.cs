namespace SubmittalTracker.Application.Shared.Contracts;

/// <summary>
/// Request-scoped ambient context for correlation and log enrichment.
/// Distinct from <c>ICurrentUserService</c> (which owns business identity + role);
/// this interface exposes only what's needed for observability.
/// <para>
/// Global static metadata (AppName, Environment, Version, MachineName) does not
/// flow through this interface — those are Serilog enrichers, applied to every
/// log event at the sink level.
/// </para>
/// </summary>
public interface IAppContext
{
    Guid? UserId { get; }
    string? CorrelationId { get; }
    string? RequestPath { get; }
}