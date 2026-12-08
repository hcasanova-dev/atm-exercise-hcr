namespace ATM.Domain.Exceptions;

public sealed class AccountNotFoundException(int accountId)
    : Exception($"Account {accountId} was not found.");
