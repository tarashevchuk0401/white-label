using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Text;

namespace WhiteLabel.Host.Persistence;

public sealed class EfUserRepository(AppDbContext db) : IUserRepository
{
    public Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var lookupKey = IdentifierNormalization.ToLookupKey(email);
        return db.Set<ApplicationUser>().FirstOrDefaultAsync(u => u.Email == lookupKey, cancellationToken);
    }

    public Task<ApplicationUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<ApplicationUser>().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task AddAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        user.Email = IdentifierNormalization.ToLookupKey(user.Email);
        await db.Set<ApplicationUser>().AddAsync(user, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
