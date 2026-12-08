using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence;

public sealed class TransactionQueries(AtmDbContext db) : ITransactionQueries
{
    public async Task<IReadOnlyList<TransactionDto>> GetAllAsync(CancellationToken cancellationToken)
        => await Query()
            .OrderByDescending(transaction => transaction.CreatedAt)
            .Select(TransactionMapper.Projection)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TransactionDto>> GetForAccountAsync(int accountId, CancellationToken cancellationToken)
        => await Query()
            .Where(transaction => transaction.SourceAccountId == accountId || transaction.DestinationAccountId == accountId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .Select(TransactionMapper.Projection)
            .ToListAsync(cancellationToken);

    private IQueryable<Transaction> Query()
        => db.Transactions.AsNoTracking();
}
