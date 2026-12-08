using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence;

public sealed class TransactionRepository(AtmDbContext db) : ITransactionRepository
{
    public async Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken)
        => await Query()
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Transaction>> GetForAccountAsync(int accountId, CancellationToken cancellationToken)
        => await Query()
            .Where(transaction => transaction.SourceAccountId == accountId || transaction.DestinationAccountId == accountId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ToListAsync(cancellationToken);

    public void Add(Transaction transaction)
        => db.Transactions.Add(transaction);

    private IQueryable<Transaction> Query()
        => db.Transactions.AsNoTracking()
            .Include(transaction => transaction.SourceAccount)
            .Include(transaction => transaction.DestinationAccount);
}
