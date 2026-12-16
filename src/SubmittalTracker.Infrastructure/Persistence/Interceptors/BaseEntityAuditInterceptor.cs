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
/// <para>
/// <b>No-HttpContext behavior:</b> when there is no HttpContext (seeding, tests, future
/// background jobs) the interceptor cannot resolve a user. In that case
/// <see cref="BaseEntity.CreatedByUserId"/> is left untouched — a pre-set value
/// (assigned by the caller before SaveChanges) is preserved rather than nulled out.
/// This matters for entities whose schema maps CreatedByUserId with IsRequired()
/// (SubmittalDocument → UploadedByUserId): nulling it would violate NOT NULL.
/// In production every request has an authenticated principal, so userId is
/// non-null and the assignment happens exactly as before.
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

                // Only set CreatedByUserId when an authenticated user is in scope.
                // Overwriting a pre-set value with null would violate NOT NULL
                // constraints (e.g., SubmittalDocuments.UploadedByUserId) on entities
                // created outside an HTTP context (seeding, tests, background jobs).
                if (userId is not null)
                    entry.Entity.CreatedByUserId = userId;
            }
        }
    }
}