using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Transaction>> GetForAccountAsync(int accountId, CancellationToken cancellationToken);
    void Add(Transaction transaction);
}
