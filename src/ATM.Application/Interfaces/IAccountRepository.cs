using ATM.Application.DTOs;
using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface IAccountRepository
{
    Task<IReadOnlyList<AccountDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<AccountDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<BankAccount?> GetForUpdateAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
}
