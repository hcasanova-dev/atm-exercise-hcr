using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface IAccountRepository
{
    Task<IReadOnlyList<BankAccount>> GetAllAsync(CancellationToken cancellationToken);
    Task<BankAccount?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
}
