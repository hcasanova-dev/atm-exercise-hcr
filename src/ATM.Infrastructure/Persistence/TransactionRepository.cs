using ATM.Application.Interfaces;
using ATM.Domain.Entities;

namespace ATM.Infrastructure.Persistence;

public sealed class TransactionRepository(AtmDbContext db) : ITransactionRepository
{
    public void Add(Transaction transaction)
        => db.Transactions.Add(transaction);
}
