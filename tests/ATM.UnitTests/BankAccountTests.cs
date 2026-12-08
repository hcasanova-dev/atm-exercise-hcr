using ATM.Domain.Entities;
using ATM.Domain.Exceptions;

namespace ATM.UnitTests;

public sealed class BankAccountTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.001)]
    public void Invalid_amounts_cannot_change_balance(decimal amount)
    {
        var account = new BankAccount();
        account.Deposit(100m);

        Assert.Throws<BusinessRuleException>(() => account.Deposit(amount));
        Assert.Throws<BusinessRuleException>(() => account.Withdraw(amount));
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void Withdrawal_cannot_exceed_balance()
    {
        var account = new BankAccount();
        account.Deposit(100m);

        Assert.Throws<BusinessRuleException>(() => account.Withdraw(100.01m));
        Assert.Equal(100m, account.Balance);
        account.Withdraw(100m);
        Assert.Equal(0m, account.Balance);
    }
}
