using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ATM.Infrastructure.Persistence;

public sealed class TransactionRepository(AtmDbContext db) : ITransactionRepository
{
    private static readonly Expression<Func<Transaction, TransactionDto>> Projection = transaction =>
        new TransactionDto(transaction.Id, transaction.TransactionType, transaction.Amount, transaction.Description, transaction.CreatedAt,
            transaction.SourceAccountId, transaction.SourceAccount != null ? transaction.SourceAccount.AccountName : null,
            transaction.DestinationAccountId, transaction.DestinationAccount != null ? transaction.DestinationAccount.AccountName : null);
    private static readonly Func<Transaction, TransactionDto> MapToDto = Projection.Compile();

    public async Task<IReadOnlyList<TransactionDto>> GetAllAsync(CancellationToken cancellationToken)
        => await Query()
            .OrderByDescending(transaction => transaction.CreatedAt)
            .Select(Projection)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TransactionDto>> GetForAccountAsync(int accountId, CancellationToken cancellationToken)
        => await Query()
            .Where(transaction => transaction.SourceAccountId == accountId || transaction.DestinationAccountId == accountId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .Select(Projection)
            .ToListAsync(cancellationToken);

    public void Add(Transaction transaction)
        => db.Transactions.Add(transaction);

    public TransactionDto ToDto(Transaction transaction)
        => MapToDto(transaction);

    private IQueryable<Transaction> Query()
        => db.Transactions.AsNoTracking();
}
