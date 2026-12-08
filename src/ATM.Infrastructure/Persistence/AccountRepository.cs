using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence;

public sealed class AccountRepository(AtmDbContext db) : IAccountRepository
{
    public Task<BankAccount?> GetForUpdateAsync(int id, CancellationToken cancellationToken)
        => db.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);
}
