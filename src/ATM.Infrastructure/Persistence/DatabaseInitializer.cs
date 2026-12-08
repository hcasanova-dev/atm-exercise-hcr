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
            CreateAccount("10000001", "Checking Account", 1000m),
            CreateAccount("20000001", "Savings Account", 2000m));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static BankAccount CreateAccount(string number, string name, decimal openingBalance)
    {
        var account = new BankAccount { AccountNumber = number, AccountName = name, CreatedAt = DateTime.UtcNow };
        account.Deposit(openingBalance);
        return account;
    }
}
