using ATM.Domain.Exceptions;

namespace ATM.Domain.Entities;

public sealed class BankAccount
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal Balance { get; private set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<Transaction> SourceTransactions { get; set; } = [];
    public ICollection<Transaction> DestinationTransactions { get; set; } = [];

    public void Deposit(decimal amount)
    {
        TransactionAmount.Validate(amount);
        Balance += amount;
    }

    public void Withdraw(decimal amount)
    {
        TransactionAmount.Validate(amount);
        if (Balance < amount)
            throw new BusinessRuleException("Insufficient funds.");
        Balance -= amount;
    }
}
