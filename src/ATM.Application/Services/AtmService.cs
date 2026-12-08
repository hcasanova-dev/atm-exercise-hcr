using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain;
using ATM.Domain.Entities;
using ATM.Domain.Enums;
using ATM.Domain.Exceptions;

namespace ATM.Application.Services;

public sealed class AtmService(
    IAccountQueries accountQueries,
    IAccountRepository accountRepository,
    ITransactionQueries transactionQueries,
    ITransactionRepository transactionRepository,
    ITransactionMapper transactionMapper,
    IAtmUnitOfWork unitOfWork) : IAtmService
{
    public Task<IReadOnlyList<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken)
        => accountQueries.GetAllAsync(cancellationToken);

    public async Task<AccountDto> GetAccountAsync(int id, CancellationToken cancellationToken)
    {
        return await accountQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new AccountNotFoundException(id);
    }

    public async Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(int? accountId, CancellationToken cancellationToken)
    {
        if (accountId.HasValue)
        {
            if (!await accountQueries.ExistsAsync(accountId.Value, cancellationToken))
                throw new AccountNotFoundException(accountId.Value);
            return await transactionQueries.GetForAccountAsync(accountId.Value, cancellationToken);
        }

        return await transactionQueries.GetAllAsync(cancellationToken);
    }

    public Task<TransactionDto> DepositAsync(AccountAmountRequest request, CancellationToken cancellationToken)
        => ExecuteAccountOperationAsync(request, TransactionType.Deposit, cancellationToken);

    public Task<TransactionDto> WithdrawAsync(AccountAmountRequest request, CancellationToken cancellationToken)
        => ExecuteAccountOperationAsync(request, TransactionType.Withdrawal, cancellationToken);

    public async Task<TransactionDto> TransferAsync(TransferRequest request, CancellationToken cancellationToken)
    {
        TransactionAmount.Validate(request.Amount);
        if (request.SourceAccountId == request.DestinationAccountId)
            throw new BusinessRuleException("Source and destination accounts must be different.");

        var transfer = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var source = await accountRepository.GetForUpdateAsync(request.SourceAccountId, token)
                ?? throw new AccountNotFoundException(request.SourceAccountId);
            var destination = await accountRepository.GetForUpdateAsync(request.DestinationAccountId, token)
                ?? throw new AccountNotFoundException(request.DestinationAccountId);

            source.Withdraw(request.Amount);
            destination.Deposit(request.Amount);
            var entry = new Transaction
            {
                SourceAccountId = source.Id,
                DestinationAccountId = destination.Id,
                TransactionType = TransactionType.Transfer,
                Amount = request.Amount,
                Description = request.Description ?? $"Transfer from {source.AccountName} to {destination.AccountName}",
                CreatedAt = DateTime.UtcNow,
                SourceAccount = source,
                DestinationAccount = destination
            };
            transactionRepository.Add(entry);
            return entry;
        }, cancellationToken);

        return transactionMapper.ToDto(transfer);
    }

    private async Task<TransactionDto> ExecuteAccountOperationAsync(AccountAmountRequest request, TransactionType type, CancellationToken cancellationToken)
    {
        TransactionAmount.Validate(request.Amount);
        var entry = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var account = await accountRepository.GetForUpdateAsync(request.AccountId, token)
                ?? throw new AccountNotFoundException(request.AccountId);

            if (type == TransactionType.Withdrawal)
                account.Withdraw(request.Amount);
            else
                account.Deposit(request.Amount);

            var transaction = new Transaction
            {
                DestinationAccountId = type == TransactionType.Deposit ? account.Id : null,
                SourceAccountId = type == TransactionType.Withdrawal ? account.Id : null,
                TransactionType = type,
                Amount = request.Amount,
                Description = request.Description ?? $"{type} for {account.AccountName}",
                CreatedAt = DateTime.UtcNow,
                SourceAccount = type == TransactionType.Withdrawal ? account : null,
                DestinationAccount = type == TransactionType.Deposit ? account : null
            };
            transactionRepository.Add(transaction);
            return transaction;
        }, cancellationToken);

        return transactionMapper.ToDto(entry);
    }
}
