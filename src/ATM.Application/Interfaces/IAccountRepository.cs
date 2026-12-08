using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface IAccountRepository
{
    Task<BankAccount?> GetForUpdateAsync(int id, CancellationToken cancellationToken);
}
