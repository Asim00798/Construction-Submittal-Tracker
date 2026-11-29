namespace SubmittalTracker.Application.Shared.Constants;

/// <summary>
/// Well-known keys used for cross-layer context propagation via
/// <c>HttpContext.Items</c> and Serilog's log context. Kept in Application so
/// any layer that references Application can use them without depending on Web
/// or Infrastructure directly.
/// </summary>
public static class ContextKeys
{
    public const string CorrelationId = "CorrelationId";
    public const string UserId = "UserId";
}