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
        // 1. Validate required arguments.
        ValidateInputs(email, displayName, initialPassword);

        // 2. Build both entities. The domain factory generates the Id that the
        //    Identity row will mirror — both rows share the same Guid.
        var domainUser = User.Create(email, displayName, role);
        var appUser = BuildIdentityUser(email, domainUser.Id);

        // 3. Persist both rows atomically. Any failure rolls back the transaction.
        await PersistAtomicallyAsync(appUser, domainUser, initialPassword, ct);

        // 4. Log success.
        _logger.LogInformation(
            "User {UserId} ({Email}, Role={Role}) provisioned",
            domainUser.Id, domainUser.Email.Value, domainUser.Role);

        return domainUser;
    }

    // ── Extracted helpers ───────────────────────────────────────────

    private static void ValidateInputs(string email, string displayName, string initialPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(initialPassword);
    }

    private static ApplicationUser BuildIdentityUser(string email, Guid id) =>
        new() { Id = id, UserName = email, Email = email };

    /// <summary>
    /// Wraps the two-row write in a single transaction: Identity row first,
    /// domain row second, commit. Any failure rolls back both.
    /// </summary>
    private async Task PersistAtomicallyAsync(
        ApplicationUser appUser,
        User domainUser,
        string initialPassword,
        CancellationToken ct)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            await CreateIdentityRowAsync(appUser, initialPassword);
            await StageDomainRowAsync(domainUser, ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    /// <summary>
    /// Creates the AspNetUsers row via <see cref="UserManager{TUser}"/>.
    /// On failure, delegates to <see cref="ThrowClassifiedFailure"/> which picks
    /// the right exception type based on the identity error codes.
    /// </summary>
    private async Task CreateIdentityRowAsync(
        ApplicationUser appUser,
        string initialPassword)
    {
        var result = await _userManager.CreateAsync(appUser, initialPassword);
        if (!result.Succeeded)
            ThrowClassifiedFailure(result, appUser.Email!);
    }

    /// <summary>
    /// Stages the domain User row and saves it within the caller's transaction.
    /// </summary>
    private async Task StageDomainRowAsync(User domainUser, CancellationToken ct)
    {
        _context.BusinessUsers.Add(domainUser);
        await _context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Classifies an <see cref="IdentityResult"/> failure into the correct
    /// exception type:
    /// <list type="bullet">
    ///   <item><b>Duplicate email/username</b> → <see cref="ConflictException"/> (409).</item>
    ///   <item><b>All other failures</b> (password policy, invalid email format, etc.)
    ///   → <see cref="InvariantViolationException"/> (400, and it is a
    ///   <see cref="DomainException"/>).</item>
    /// </list>
    /// The distinction matters: seeder and API both handle domain exceptions differently
    /// from conflicts, and callers rely on the 400 vs. 409 distinction.
    /// </summary>
    private static void ThrowClassifiedFailure(IdentityResult result, string email)
    {
        if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            throw new ConflictException($"A user with email '{email}' already exists.");
        }

        var reasons = string.Join("; ",
            result.Errors.Select(e => $"{e.Code}: {e.Description}"));
        throw new InvariantViolationException($"User creation failed: {reasons}");
    }
}