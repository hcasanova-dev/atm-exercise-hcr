using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using ATM.Domain.Enums;
using ATM.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ATM.Application.Services;

public sealed class AtmService(IAtmDbContext db) : IAtmService
{
    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(CancellationToken cancellationToken)
        => await db.Accounts.AsNoTracking().OrderBy(account => account.Id)
            .Select(account => new AccountDto(account.Id, account.AccountNumber, account.AccountName, account.Balance, account.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<AccountDto> GetAccountAsync(int id, CancellationToken cancellationToken)
        => await db.Accounts.AsNoTracking().Where(account => account.Id == id)
            .Select(account => new AccountDto(account.Id, account.AccountNumber, account.AccountName, account.Balance, account.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AccountNotFoundException(id);

    public async Task<IReadOnlyList<TransactionDto>> GetTransactionsAsync(int? accountId, CancellationToken cancellationToken)
    {
        var query = db.Transactions.AsNoTracking()
            .Include(transaction => transaction.SourceAccount)
            .Include(transaction => transaction.DestinationAccount)
            .AsQueryable();

        if (accountId.HasValue)
        {
            if (!await db.Accounts.AnyAsync(account => account.Id == accountId.Value, cancellationToken))
                throw new AccountNotFoundException(accountId.Value);

            query = query.Where(transaction => transaction.SourceAccountId == accountId.Value || transaction.DestinationAccountId == accountId.Value);
        }

        return await query.OrderByDescending(transaction => transaction.CreatedAt)
            .Select(transaction => ToDto(transaction))
            .ToListAsync(cancellationToken);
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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var source = await db.Accounts.SingleOrDefaultAsync(account => account.Id == request.SourceAccountId, cancellationToken)
            ?? throw new AccountNotFoundException(request.SourceAccountId);
        var destination = await db.Accounts.SingleOrDefaultAsync(account => account.Id == request.DestinationAccountId, cancellationToken)
            ?? throw new AccountNotFoundException(request.DestinationAccountId);

        EnsureSufficientFunds(source, request.Amount);
        source.Balance -= request.Amount;
        destination.Balance += request.Amount;
        var transfer = new Transaction
        {
            SourceAccountId = source.Id,
            DestinationAccountId = destination.Id,
            TransactionType = TransactionType.Transfer,
            Amount = request.Amount,
            Description = request.Description ?? $"Transfer from {source.AccountName} to {destination.AccountName}",
            CreatedAt = DateTime.UtcNow
        };
        db.Transactions.Add(transfer);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        transfer.SourceAccount = source;
        transfer.DestinationAccount = destination;
        return ToDto(transfer);
    }

    private async Task<TransactionDto> ExecuteAccountOperationAsync(AccountAmountRequest request, TransactionType type, CancellationToken cancellationToken)
    {
        ValidateAmount(request.Amount);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == request.AccountId, cancellationToken)
            ?? throw new AccountNotFoundException(request.AccountId);

        if (type == TransactionType.Withdrawal)
            EnsureSufficientFunds(account, request.Amount);

        account.Balance += type == TransactionType.Deposit ? request.Amount : -request.Amount;
        var entry = new Transaction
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
        db.Transactions.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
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
