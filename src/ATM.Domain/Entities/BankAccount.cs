namespace ATM.Domain.Entities;

public sealed class BankAccount
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<Transaction> SourceTransactions { get; set; } = [];
    public ICollection<Transaction> DestinationTransactions { get; set; } = [];
}
