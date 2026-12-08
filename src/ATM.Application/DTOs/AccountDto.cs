namespace ATM.Application.DTOs;

public sealed record AccountDto(
    int Id,
    string AccountNumber,
    string AccountName,
    decimal Balance,
    DateTime CreatedAt);
