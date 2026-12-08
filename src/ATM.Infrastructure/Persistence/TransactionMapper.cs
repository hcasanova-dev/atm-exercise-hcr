using System.Linq.Expressions;
using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain.Entities;

namespace ATM.Infrastructure.Persistence;

public sealed class TransactionMapper : ITransactionMapper
{
    internal static readonly Expression<Func<Transaction, TransactionDto>> Projection = transaction =>
        new TransactionDto(transaction.Id, transaction.TransactionType, transaction.Amount, transaction.Description, transaction.CreatedAt,
            transaction.SourceAccountId, transaction.SourceAccount != null ? transaction.SourceAccount.AccountName : null,
            transaction.DestinationAccountId, transaction.DestinationAccount != null ? transaction.DestinationAccount.AccountName : null);
    private static readonly Func<Transaction, TransactionDto> MapToDto = Projection.Compile();

    public TransactionDto ToDto(Transaction transaction)
        => MapToDto(transaction);
}
