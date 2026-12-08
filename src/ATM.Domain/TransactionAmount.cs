using ATM.Domain.Exceptions;

namespace ATM.Domain;

public static class TransactionAmount
{
    public static void Validate(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new BusinessRuleException("Amount must be greater than zero and have at most two decimal places.");
    }
}
