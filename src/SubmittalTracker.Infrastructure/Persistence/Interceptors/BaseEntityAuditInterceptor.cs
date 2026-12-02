using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SubmittalTracker.Application.Shared.Contracts;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Shared.Abstractions;

namespace SubmittalTracker.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Sets CreatedAt and CreatedByUserId on newly inserted BaseEntity instances.
/// Never touches modified or deleted entities (audit fields are immutable after insert).
/// </summary>
public sealed class BaseEntityAuditInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserService _currentUser;

    public BaseEntityAuditInterceptor(ICurrentUserService currentUser) => _currentUser = currentUser;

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
        var userId = _currentUser.UserId;   // null for unauthenticated/system operations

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