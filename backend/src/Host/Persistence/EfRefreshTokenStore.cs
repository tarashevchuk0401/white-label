using Microsoft.EntityFrameworkCore;
using WhiteLabel.Modules.Identity;

namespace WhiteLabel.Host.Persistence;

public sealed class EfRefreshTokenStore(AppDbContext db) : IRefreshTokenStore
{
    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default) =>
        await db.Set<RefreshToken>().AddAsync(token, cancellationToken);

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task RevokeChainAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        var current = token;
        while (current.ReplacedByTokenHash is not null)
        {
            var next = await db.Set<RefreshToken>()
                .FirstOrDefaultAsync(t => t.TokenHash == current.ReplacedByTokenHash, cancellationToken);

            if (next is null)
            {
                break;
            }

            next.RevokedAt ??= DateTimeOffset.UtcNow;
            current = next;
        }

        token.RevokedAt ??= DateTimeOffset.UtcNow;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
