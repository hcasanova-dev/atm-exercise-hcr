using ATM.Application.DTOs;
using ATM.Domain.Entities;

namespace ATM.Application.Interfaces;

public interface ITransactionMapper
{
    TransactionDto ToDto(Transaction transaction);
}
