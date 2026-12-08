using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface ITransactionRepository
{
    void Add(Transaction transaction);
}
