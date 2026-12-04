using Microsoft.AspNetCore.Http;
using SubmittalTracker.Application.Shared.Constants;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Users.Contracts;

namespace SubmittalTracker.Infrastructure.Logging;

/// <summary>
/// Request-scoped <see cref="IAppContext"/>. Reads the correlation ID from
/// <c>HttpContext.Items</c> (set by <c>CorrelationIdMiddleware</c>) and the user ID
/// from <see cref="ICurrentUserService"/> (which resolves claims without a DB query).
/// </summary>
public sealed class ApplicationContext : IAppContext
{
    private readonly IHttpContextAccessor _http;
    private readonly ICurrentUserService _currentUser;

    public ApplicationContext(IHttpContextAccessor http, ICurrentUserService currentUser)
    {
        _http = http;
        _currentUser = currentUser;
    }

    public Guid? UserId => _currentUser.UserId;

    public string? CorrelationId =>
        _http.HttpContext?.Items[ContextKeys.CorrelationId]?.ToString();

    public string? RequestPath =>
        _http.HttpContext?.Request.Path.Value;
}