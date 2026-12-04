using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using SubmittalTracker.Application.Shared.Exceptions;
using SubmittalTracker.Application.Users.Contracts;
using SubmittalTracker.Domain.Shared.Exceptions;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Domain.Users.Enums;
using SubmittalTracker.Infrastructure.Persistence.Context;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;

namespace SubmittalTracker.Infrastructure.Security.Identity.Services;

/// <summary>
/// The single path for user creation. Creates the ASP.NET Core Identity row
/// (<see cref="ApplicationUser"/>) and the domain <see cref="User"/> row atomically,
/// both sharing the same <see cref="Guid"/> Id. The two write operations share the
/// scoped <see cref="SubmittalTrackerDbContext"/>, so <c>UserManager.CreateAsync</c>
/// and the domain <c>SaveChanges</c> participate in the same transaction.
/// </summary>
public sealed class UserProvisioningService : IUserProvisioningService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SubmittalTrackerDbContext _context;
    private readonly ILogger<UserProvisioningService> _logger;

    public UserProvisioningService(
        UserManager<ApplicationUser> userManager,
        SubmittalTrackerDbContext context,
        ILogger<UserProvisioningService> logger)
    {
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    public async Task<User> CreateUserAsync(
        string email,
        string displayName,
        UserRole role,
        string initialPassword,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(initialPassword);

        // Build the domain entity first — this generates the Id that the Identity
        // row will mirror. Both rows share the same Guid.
        var domainUser = User.Create(email, displayName, role);

        var appUser = new ApplicationUser
        {
            Id = domainUser.Id,
            UserName = email,
            Email = email
        };

        await using var tx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            // 1. Create AspNetUsers row (UserManager.Save internally participates in tx).
            var createResult = await _userManager.CreateAsync(appUser, initialPassword);
            if (!createResult.Succeeded)
            {
                var duplicateErrors = createResult.Errors
                    .Where(e => e.Code is "DuplicateEmail" or "DuplicateUserName")
                    .ToList();

                if (duplicateErrors.Count > 0)
                {
                    throw new ConflictException(
                        $"A user with email '{email}' already exists.");
                }

                // Password policy or other validation failures → 400 (InvariantViolationException)
                var reasons = string.Join("; ",
                    createResult.Errors.Select(e => $"{e.Code}: {e.Description}"));
                throw new InvariantViolationException(
                    $"User creation failed: {reasons}");
            }

            // 2. Stage the domain User row.
            _context.BusinessUsers.Add(domainUser);
            await _context.SaveChangesAsync(ct);

            // 3. Commit both atomically.
            await tx.CommitAsync(ct);

            _logger.LogInformation(
                "User {UserId} ({Email}, Role={Role}) provisioned",
                domainUser.Id, domainUser.Email.Value, domainUser.Role);

            return domainUser;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}