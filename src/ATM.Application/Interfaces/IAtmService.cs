using ATM.Application.DTOs;

namespace ATM.Application.Interfaces;

public interface IAtmService
{
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken);
    Task<AccountDto> GetAccountAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(int? accountId, CancellationToken cancellationToken);
    Task<TransactionDto> DepositAsync(AccountAmountRequest request, CancellationToken cancellationToken);
    Task<TransactionDto> WithdrawAsync(AccountAmountRequest request, CancellationToken cancellationToken);
    Task<TransactionDto> TransferAsync(TransferRequest request, CancellationToken cancellationToken);
}
