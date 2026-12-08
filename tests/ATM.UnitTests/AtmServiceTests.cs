using ATM.Application.DTOs;
using ATM.Application.Services;
using ATM.Domain.Entities;
using ATM.Domain.Enums;
using ATM.Domain.Exceptions;
using ATM.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ATM.UnitTests;

public sealed class AtmServiceTests : IAsyncLifetime
{
    private SqliteConnection connection = null!;
    private AtmDbContext db = null!;
    private AtmService service = null!;

    public async Task InitializeAsync()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        db = new AtmDbContext(new DbContextOptionsBuilder<AtmDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Accounts.AddRange(
            new() { Id = 1, AccountNumber = "10000001", AccountName = "Checking", Balance = 1000m, CreatedAt = DateTime.UtcNow },
            new() { Id = 2, AccountNumber = "20000001", AccountName = "Savings", Balance = 2000m, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        service = new AtmService(new AccountRepository(db), new TransactionRepository(db), new AtmUnitOfWork(db));
    }

    public async Task DisposeAsync()
    {
        await db.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task Sqlite_runtime_is_new_enough_to_address_cve_2025_6965()
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT sqlite_version()";
        var version = Assert.IsType<string>(await command.ExecuteScalarAsync());

        Assert.True(Version.Parse(version) >= new Version(3, 50, 2), $"SQLite {version} is older than 3.50.2.");
    }

    [Fact]
    public async Task Deposit_increases_balance_and_creates_history()
    {
        var result = await service.DepositAsync(new AccountAmountRequest(1, 125.50m, null), CancellationToken.None);

        var account = await db.Accounts.SingleAsync(account => account.Id == 1);
        var persisted = await db.Transactions.SingleAsync();
        Assert.Equal(1125.50m, account.Balance);
        Assert.Equal(persisted.Id, result.Id);
        Assert.Equal(TransactionType.Deposit, result.TransactionType);
        Assert.Equal(125.50m, result.Amount);
        Assert.Equal("Deposit for Checking", result.Description);
        Assert.Null(result.SourceAccountId);
        Assert.Null(result.SourceAccountName);
        Assert.Equal(1, result.DestinationAccountId);
        Assert.Equal("Checking", result.DestinationAccountName);
    }

    [Fact]
    public async Task Withdrawal_decreases_balance()
    {
        await service.WithdrawAsync(new AccountAmountRequest(1, 100m, null), CancellationToken.None);

        Assert.Equal(900m, (await db.Accounts.FindAsync(1))!.Balance);
    }

    [Fact]
    public async Task Withdrawal_with_insufficient_funds_does_not_change_state()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.WithdrawAsync(new AccountAmountRequest(1, 1001m, null), CancellationToken.None));

        Assert.Equal(1000m, (await db.Accounts.FindAsync(1))!.Balance);
        Assert.Empty(await db.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Transfer_moves_money_and_creates_history()
    {
        var result = await service.TransferAsync(new TransferRequest(1, 2, 250m, null), CancellationToken.None);

        Assert.Equal(750m, (await db.Accounts.FindAsync(1))!.Balance);
        Assert.Equal(2250m, (await db.Accounts.FindAsync(2))!.Balance);
        Assert.Equal(1, await db.Transactions.CountAsync());
        Assert.Equal(1, result.SourceAccountId);
        Assert.Equal("Checking", result.SourceAccountName);
        Assert.Equal(2, result.DestinationAccountId);
        Assert.Equal("Savings", result.DestinationAccountName);
    }

    [Fact]
    public async Task Account_queries_return_details_without_tracking()
    {
        db.ChangeTracker.Clear();

        var accounts = await service.GetAccountsAsync(CancellationToken.None);
        var account = await service.GetAccountAsync(1, CancellationToken.None);

        Assert.Equal(new[] { 1, 2 }, accounts.Select(item => item.Id));
        Assert.Equal("10000001", account.AccountNumber);
        Assert.Equal("Checking", account.AccountName);
        Assert.Equal(1000m, account.Balance);
        Assert.Empty(db.ChangeTracker.Entries());
        await Assert.ThrowsAsync<AccountNotFoundException>(() => service.GetAccountAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task Transfer_with_insufficient_funds_does_not_change_state()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.TransferAsync(new TransferRequest(1, 2, 1001m, null), CancellationToken.None));

        Assert.Equal(1000m, (await db.Accounts.FindAsync(1))!.Balance);
        Assert.Equal(2000m, (await db.Accounts.FindAsync(2))!.Balance);
        Assert.Empty(await db.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Transfer_to_same_account_is_rejected()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.TransferAsync(new TransferRequest(1, 1, 10m, null), CancellationToken.None));
        Assert.Empty(await db.Transactions.ToListAsync());
    }

    [Fact]
    public async Task GetTransactions_orders_results_and_filters_by_account()
    {
        var deposit = new Transaction
        {
            DestinationAccountId = 1,
            TransactionType = TransactionType.Deposit,
            Amount = 50m,
            Description = "Deposit",
            CreatedAt = DateTime.UtcNow.AddMinutes(-1)
        };
        var transfer = new Transaction
        {
            SourceAccountId = 1,
            DestinationAccountId = 2,
            TransactionType = TransactionType.Transfer,
            Amount = 25m,
            Description = "Transfer",
            CreatedAt = DateTime.UtcNow
        };
        db.Transactions.AddRange(deposit, transfer);
        await db.SaveChangesAsync();

        var allTransactions = await service.GetTransactionsAsync(null, CancellationToken.None);
        var savingsTransactions = await service.GetTransactionsAsync(2, CancellationToken.None);

        Assert.Equal(new[] { transfer.Id, deposit.Id }, allTransactions.Select(transaction => transaction.Id));
        Assert.Equal("Checking", allTransactions[0].SourceAccountName);
        Assert.Equal("Savings", allTransactions[0].DestinationAccountName);
        Assert.Null(allTransactions[1].SourceAccountName);
        Assert.Equal("Checking", allTransactions[1].DestinationAccountName);
        Assert.Single(savingsTransactions);
        Assert.Equal(transfer.Id, savingsTransactions[0].Id);
        await Assert.ThrowsAsync<AccountNotFoundException>(() => service.GetTransactionsAsync(99, CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Non_positive_amount_is_rejected(decimal amount)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DepositAsync(new AccountAmountRequest(1, amount, null), CancellationToken.None));
        Assert.Empty(await db.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Amount_with_more_than_two_decimal_places_is_rejected()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DepositAsync(new AccountAmountRequest(1, 1.001m, null), CancellationToken.None));
        Assert.Empty(await db.Transactions.ToListAsync());
    }
}
