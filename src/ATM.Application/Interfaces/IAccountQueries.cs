using ATM.Application.DTOs;

namespace ATM.Application.Interfaces;

public interface IAccountQueries
{
    Task<IReadOnlyList<AccountDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<AccountDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
}
