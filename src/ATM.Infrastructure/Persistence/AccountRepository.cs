using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence;

public sealed class AccountRepository(AtmDbContext db) : IAccountRepository
{
    public async Task<IReadOnlyList<BankAccount>> GetAllAsync(CancellationToken cancellationToken)
        => await db.Accounts.AsNoTracking()
            .OrderBy(account => account.Id)
            .ToListAsync(cancellationToken);

    public Task<BankAccount?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => db.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken)
        => db.Accounts.AsNoTracking().AnyAsync(account => account.Id == id, cancellationToken);
}
