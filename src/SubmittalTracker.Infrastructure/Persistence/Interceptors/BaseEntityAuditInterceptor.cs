using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SubmittalTracker.Domain.Shared.Abstractions;

namespace SubmittalTracker.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Sets CreatedAt and CreatedByUserId on newly inserted BaseEntity instances.
/// Never touches modified or deleted entities (audit fields are immutable after insert).
/// <para>
/// Reads the current user from <see cref="IHttpContextAccessor"/> directly — NOT from
/// <c>ICurrentUserService</c>. The service injects <c>SubmittalTrackerDbContext</c> (for
/// GetProjectMembershipsAsync); injecting it here would create a construction cycle
/// (DbContext → interceptor → ICurrentUserService → DbContext). <see cref="IHttpContextAccessor"/>
/// is a singleton with no downstream dependencies, so the chain terminates cleanly.
/// </para>
/// </summary>
public sealed class BaseEntityAuditInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _http;

    public BaseEntityAuditInterceptor(IHttpContextAccessor http) => _http = http;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void ApplyAudit(DbContext? context)
    {
        if (context is null) return;

        var now = DateTimeOffset.UtcNow;

        var claim = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? userId = Guid.TryParse(claim, out var id) ? id : null;

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedByUserId = userId;
            }
        }
    }
}