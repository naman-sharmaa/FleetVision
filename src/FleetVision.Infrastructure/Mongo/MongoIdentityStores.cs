using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;
using FleetVision.Core.Entities;

namespace FleetVision.Infrastructure.Mongo;

public class MongoUserStore :
    IUserStore<ApplicationUser>,
    IUserPasswordStore<ApplicationUser>,
    IUserEmailStore<ApplicationUser>,
    IUserRoleStore<ApplicationUser>,
    IUserPhoneNumberStore<ApplicationUser>,
    IUserSecurityStampStore<ApplicationUser>,
    IUserLockoutStore<ApplicationUser>,
    IQueryableUserStore<ApplicationUser>
{
    private readonly MongoDbContext _mongo;

    public MongoUserStore(MongoDbContext mongo)
    {
        _mongo = mongo;
    }

    public IQueryable<ApplicationUser> Users =>
        _mongo.Users.AsQueryable().ToList().Select(ToEntity).AsQueryable();

    public void Dispose() { }

    public async Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _mongo.EnsureIndexesAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(user.Id))
            user.Id = Guid.NewGuid().ToString();

        var doc = ToDocument(user, new List<string>());
        await _mongo.Users.InsertOneAsync(doc, cancellationToken: cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existing = await _mongo.Users.Find(u => u.Id == user.Id).FirstOrDefaultAsync(cancellationToken);
        var roles = existing?.Roles ?? new List<string>();

        var doc = ToDocument(user, roles);
        await _mongo.Users.ReplaceOneAsync(u => u.Id == user.Id, doc, new ReplaceOptions { IsUpsert = true }, cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _mongo.Users.DeleteOneAsync(u => u.Id == user.Id, cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var doc = await _mongo.Users.Find(u => u.Id == userId).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : ToEntity(doc);
    }

    public async Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var doc = await _mongo.Users.Find(u => u.NormalizedUserName == normalizedUserName).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : ToEntity(doc);
    }

    public async Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var doc = await _mongo.Users.Find(u => u.NormalizedEmail == normalizedEmail).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : ToEntity(doc);
    }

    public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.Id);
    public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.UserName);
    public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken ct)
    {
        user.UserName = userName;
        return Task.CompletedTask;
    }
    public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.NormalizedUserName);
    public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken ct)
    {
        user.NormalizedUserName = normalizedName;
        return Task.CompletedTask;
    }

    // Password
    public Task SetPasswordHashAsync(ApplicationUser user, string? passwordHash, CancellationToken ct)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }
    public Task<string?> GetPasswordHashAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.PasswordHash);
    public Task<bool> HasPasswordAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(!string.IsNullOrEmpty(user.PasswordHash));

    // Email
    public Task SetEmailAsync(ApplicationUser user, string? email, CancellationToken ct)
    {
        user.Email = email;
        return Task.CompletedTask;
    }
    public Task<string?> GetEmailAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.Email);
    public Task<bool> GetEmailConfirmedAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.EmailConfirmed);
    public Task SetEmailConfirmedAsync(ApplicationUser user, bool confirmed, CancellationToken ct)
    {
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }
    public Task<string?> GetNormalizedEmailAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.NormalizedEmail);
    public Task SetNormalizedEmailAsync(ApplicationUser user, string? normalizedEmail, CancellationToken ct)
    {
        user.NormalizedEmail = normalizedEmail;
        return Task.CompletedTask;
    }

    // Phone
    public Task SetPhoneNumberAsync(ApplicationUser user, string? phoneNumber, CancellationToken ct)
    {
        user.PhoneNumber = phoneNumber;
        return Task.CompletedTask;
    }
    public Task<string?> GetPhoneNumberAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.PhoneNumber);
    public Task<bool> GetPhoneNumberConfirmedAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.PhoneNumberConfirmed);
    public Task SetPhoneNumberConfirmedAsync(ApplicationUser user, bool confirmed, CancellationToken ct)
    {
        user.PhoneNumberConfirmed = confirmed;
        return Task.CompletedTask;
    }

    // Security Stamp
    public Task SetSecurityStampAsync(ApplicationUser user, string stamp, CancellationToken ct)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }
    public Task<string?> GetSecurityStampAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(user.SecurityStamp);

    // Lockout (non-blocking defaults)
    public Task<DateTimeOffset?> GetLockoutEndDateAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult<DateTimeOffset?>(null);
    public Task SetLockoutEndDateAsync(ApplicationUser user, DateTimeOffset? lockoutEnd, CancellationToken ct) => Task.CompletedTask;
    public Task<int> IncrementAccessFailedCountAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(0);
    public Task ResetAccessFailedCountAsync(ApplicationUser user, CancellationToken ct) => Task.CompletedTask;
    public Task<int> GetAccessFailedCountAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(0);
    public Task<bool> GetLockoutEnabledAsync(ApplicationUser user, CancellationToken ct) => Task.FromResult(false);
    public Task SetLockoutEnabledAsync(ApplicationUser user, bool enabled, CancellationToken ct) => Task.CompletedTask;

    // Roles
    public async Task AddToRoleAsync(ApplicationUser user, string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var role = await _mongo.Roles.Find(r => r.NormalizedName == roleName).FirstOrDefaultAsync(cancellationToken);
        var displayName = role?.Name ?? roleName;
        var update = Builders<MongoUserDocument>.Update.AddToSet(u => u.Roles, displayName);
        await _mongo.Users.UpdateOneAsync(u => u.Id == user.Id, update, cancellationToken: cancellationToken);
    }

    public async Task RemoveFromRoleAsync(ApplicationUser user, string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var doc = await _mongo.Users.Find(u => u.Id == user.Id).FirstOrDefaultAsync(cancellationToken);
        if (doc == null) return;
        doc.Roles.RemoveAll(r => r.Equals(roleName, StringComparison.OrdinalIgnoreCase));
        await _mongo.Users.UpdateOneAsync(u => u.Id == user.Id, Builders<MongoUserDocument>.Update.Set(u => u.Roles, doc.Roles), cancellationToken: cancellationToken);
    }

    public async Task<IList<string>> GetRolesAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var doc = await _mongo.Users.Find(u => u.Id == user.Id).FirstOrDefaultAsync(cancellationToken);
        return doc?.Roles ?? new List<string>();
    }

    public async Task<bool> IsInRoleAsync(ApplicationUser user, string roleName, CancellationToken cancellationToken)
    {
        var roles = await GetRolesAsync(user, cancellationToken);
        return roles.Any(r => r.Equals(roleName, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IList<ApplicationUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var docs = await _mongo.Users.Find(u => u.Roles.Any(r => r.ToUpper() == roleName.ToUpper())).ToListAsync(cancellationToken);
        return docs.Select(ToEntity).ToList();
    }

    internal static ApplicationUser ToEntity(MongoUserDocument doc) => new()
    {
        Id = doc.Id,
        UserName = doc.UserName,
        NormalizedUserName = doc.NormalizedUserName,
        Email = doc.Email,
        NormalizedEmail = doc.NormalizedEmail,
        EmailConfirmed = doc.EmailConfirmed,
        PasswordHash = doc.PasswordHash,
        SecurityStamp = doc.SecurityStamp,
        PhoneNumber = doc.PhoneNumber,
        PhoneNumberConfirmed = doc.PhoneNumberConfirmed,
        FullName = doc.FullName,
        ProfileImage = doc.ProfileImage,
        IsActive = doc.IsActive,
        CreatedAt = doc.CreatedAt
    };

    private static MongoUserDocument ToDocument(ApplicationUser user, List<string> roles) => new()
    {
        Id = user.Id,
        UserName = user.UserName ?? user.Email ?? string.Empty,
        NormalizedUserName = user.NormalizedUserName ?? (user.UserName ?? user.Email ?? string.Empty).ToUpperInvariant(),
        Email = user.Email ?? string.Empty,
        NormalizedEmail = user.NormalizedEmail ?? (user.Email ?? string.Empty).ToUpperInvariant(),
        EmailConfirmed = user.EmailConfirmed,
        PasswordHash = user.PasswordHash,
        SecurityStamp = user.SecurityStamp ?? Guid.NewGuid().ToString(),
        PhoneNumber = user.PhoneNumber,
        PhoneNumberConfirmed = user.PhoneNumberConfirmed,
        FullName = user.FullName,
        ProfileImage = user.ProfileImage,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        Roles = roles
    };
}

public class MongoRoleStore : IRoleStore<IdentityRole>
{
    private readonly MongoDbContext _mongo;

    public MongoRoleStore(MongoDbContext mongo)
    {
        _mongo = mongo;
    }

    public void Dispose() { }

    public async Task<IdentityResult> CreateAsync(IdentityRole role, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _mongo.EnsureIndexesAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(role.Id))
            role.Id = Guid.NewGuid().ToString();

        var doc = new MongoRoleDocument
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            NormalizedName = role.NormalizedName ?? (role.Name ?? string.Empty).ToUpperInvariant()
        };

        await _mongo.Roles.InsertOneAsync(doc, cancellationToken: cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(IdentityRole role, CancellationToken cancellationToken)
    {
        var doc = new MongoRoleDocument
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            NormalizedName = role.NormalizedName ?? (role.Name ?? string.Empty).ToUpperInvariant()
        };
        await _mongo.Roles.ReplaceOneAsync(r => r.Id == role.Id, doc, cancellationToken: cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(IdentityRole role, CancellationToken cancellationToken)
    {
        await _mongo.Roles.DeleteOneAsync(r => r.Id == role.Id, cancellationToken);
        return IdentityResult.Success;
    }

    public async Task<IdentityRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken)
    {
        var doc = await _mongo.Roles.Find(r => r.Id == roleId).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : new IdentityRole { Id = doc.Id, Name = doc.Name, NormalizedName = doc.NormalizedName };
    }

    public async Task<IdentityRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
    {
        var doc = await _mongo.Roles.Find(r => r.NormalizedName == normalizedRoleName).FirstOrDefaultAsync(cancellationToken);
        return doc == null ? null : new IdentityRole { Id = doc.Id, Name = doc.Name, NormalizedName = doc.NormalizedName };
    }

    public Task<string> GetRoleIdAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.Id);
    public Task<string?> GetRoleNameAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.Name);
    public Task SetRoleNameAsync(IdentityRole role, string? roleName, CancellationToken ct)
    {
        role.Name = roleName;
        return Task.CompletedTask;
    }
    public Task<string?> GetNormalizedRoleNameAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.NormalizedName);
    public Task SetNormalizedRoleNameAsync(IdentityRole role, string? normalizedName, CancellationToken ct)
    {
        role.NormalizedName = normalizedName;
        return Task.CompletedTask;
    }
}
