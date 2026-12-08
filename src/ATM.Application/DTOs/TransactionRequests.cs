namespace ATM.Application.DTOs;

public sealed record AccountAmountRequest(int AccountId, decimal Amount, string? Description);
public sealed record TransferRequest(int SourceAccountId, int DestinationAccountId, decimal Amount, string? Description);
