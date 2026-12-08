using ATM.Domain.Enums;

namespace ATM.Domain.Entities;

public sealed class Transaction
{
    public int Id { get; set; }
    public int? SourceAccountId { get; set; }
    public int? DestinationAccountId { get; set; }
    public TransactionType TransactionType { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public BankAccount? SourceAccount { get; set; }
    public BankAccount? DestinationAccount { get; set; }
}
