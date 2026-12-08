using ATM.Application.DTOs;

namespace ATM.Application.Interfaces;

public interface ITransactionQueries
{
    Task<IReadOnlyList<TransactionDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<TransactionDto>> GetForAccountAsync(int accountId, CancellationToken cancellationToken);
}
