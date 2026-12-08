using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ATM.Infrastructure.Persistence;

public sealed class AccountRepository(AtmDbContext db) : IAccountRepository
{
    private static readonly Expression<Func<BankAccount, AccountDto>> Projection = account =>
        new AccountDto(account.Id, account.AccountNumber, account.AccountName, account.Balance, account.CreatedAt);

    public async Task<IReadOnlyList<AccountDto>> GetAllAsync(CancellationToken cancellationToken)
        => await db.Accounts.AsNoTracking()
            .OrderBy(account => account.Id)
            .Select(Projection)
            .ToListAsync(cancellationToken);

    public Task<AccountDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => db.Accounts.AsNoTracking()
            .Where(account => account.Id == id)
            .Select(Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<BankAccount?> GetForUpdateAsync(int id, CancellationToken cancellationToken)
        => db.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken)
        => db.Accounts.AsNoTracking().AnyAsync(account => account.Id == id, cancellationToken);
}
