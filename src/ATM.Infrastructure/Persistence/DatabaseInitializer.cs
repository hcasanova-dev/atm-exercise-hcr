using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(AtmDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        if (await db.Accounts.AnyAsync(cancellationToken))
            return;

        db.Accounts.AddRange(
            new BankAccount { AccountNumber = "10000001", AccountName = "Checking Account", Balance = 1000m, CreatedAt = DateTime.UtcNow },
            new BankAccount { AccountNumber = "20000001", AccountName = "Savings Account", Balance = 2000m, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync(cancellationToken);
    }
}
