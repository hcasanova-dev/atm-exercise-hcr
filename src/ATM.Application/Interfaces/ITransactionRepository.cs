using ATM.Application.DTOs;
using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface ITransactionRepository
{
    Task<IReadOnlyList<TransactionDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<TransactionDto>> GetForAccountAsync(int accountId, CancellationToken cancellationToken);
    void Add(Transaction transaction);
    TransactionDto ToDto(Transaction transaction);
}
