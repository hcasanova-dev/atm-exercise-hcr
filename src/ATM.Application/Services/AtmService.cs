using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using ATM.Domain.Enums;
using ATM.Domain.Exceptions;

namespace ATM.Application.Services;

public sealed class AtmService(
    IAccountRepository accountRepository,
    ITransactionRepository transactionRepository,
    IAtmUnitOfWork unitOfWork) : IAtmService
{
    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken)
        => (await accountRepository.GetAllAsync(cancellationToken))
            .Select(account => new AccountDto(account.Id, account.AccountNumber, account.AccountName, account.Balance, account.CreatedAt))
            .ToList();

    public async Task<AccountDto> GetAccountAsync(int id, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new AccountNotFoundException(id);
        return new AccountDto(account.Id, account.AccountNumber, account.AccountName, account.Balance, account.CreatedAt);
    }

    public async Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(int? accountId, CancellationToken cancellationToken)
    {
        IReadOnlyList<Transaction> transactions;
        if (accountId.HasValue)
        {
            if (!await accountRepository.ExistsAsync(accountId.Value, cancellationToken))
                throw new AccountNotFoundException(accountId.Value);
            transactions = await transactionRepository.GetForAccountAsync(accountId.Value, cancellationToken);
        }
        else
        {
            transactions = await transactionRepository.GetAllAsync(cancellationToken);
        }

        return transactions.Select(ToDto).ToList();
    }

    public Task<TransactionDto> DepositAsync(AccountAmountRequest request, CancellationToken cancellationToken)
        => ExecuteAccountOperationAsync(request, TransactionType.Deposit, cancellationToken);

    public Task<TransactionDto> WithdrawAsync(AccountAmountRequest request, CancellationToken cancellationToken)
        => ExecuteAccountOperationAsync(request, TransactionType.Withdrawal, cancellationToken);

    public async Task<TransactionDto> TransferAsync(TransferRequest request, CancellationToken cancellationToken)
    {
        ValidateAmount(request.Amount);
        if (request.SourceAccountId == request.DestinationAccountId)
            throw new BusinessRuleException("Source and destination accounts must be different.");

        var transfer = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var source = await accountRepository.GetByIdAsync(request.SourceAccountId, token)
                ?? throw new AccountNotFoundException(request.SourceAccountId);
            var destination = await accountRepository.GetByIdAsync(request.DestinationAccountId, token)
                ?? throw new AccountNotFoundException(request.DestinationAccountId);

            EnsureSufficientFunds(source, request.Amount);
            source.Balance -= request.Amount;
            destination.Balance += request.Amount;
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

        return ToDto(transfer);
    }

    private async Task<TransactionDto> ExecuteAccountOperationAsync(AccountAmountRequest request, TransactionType type, CancellationToken cancellationToken)
    {
        ValidateAmount(request.Amount);
        var entry = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var account = await accountRepository.GetByIdAsync(request.AccountId, token)
                ?? throw new AccountNotFoundException(request.AccountId);

            if (type == TransactionType.Withdrawal)
                EnsureSufficientFunds(account, request.Amount);

            account.Balance += type == TransactionType.Deposit ? request.Amount : -request.Amount;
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

        return ToDto(entry);
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new BusinessRuleException("Amount must be greater than zero and have at most two decimal places.");
    }

    private static void EnsureSufficientFunds(BankAccount account, decimal amount)
    {
        if (account.Balance < amount)
            throw new BusinessRuleException("Insufficient funds.");
    }

    private static TransactionDto ToDto(Transaction transaction)
        => new(transaction.Id, transaction.TransactionType, transaction.Amount, transaction.Description, transaction.CreatedAt,
            transaction.SourceAccountId, transaction.SourceAccount?.AccountName,
            transaction.DestinationAccountId, transaction.DestinationAccount?.AccountName);
}
