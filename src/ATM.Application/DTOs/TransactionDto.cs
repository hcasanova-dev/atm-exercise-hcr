using ATM.Domain.Enums;

namespace ATM.Application.DTOs;

public sealed record TransactionDto(
    int Id,
    TransactionType TransactionType,
    decimal Amount,
    string Description,
    DateTime CreatedAt,
    int? SourceAccountId,
    string? SourceAccountName,
    int? DestinationAccountId,
    string? DestinationAccountName);
