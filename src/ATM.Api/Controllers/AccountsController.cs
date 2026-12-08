using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(IAtmService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<AccountDto>> GetAccounts(CancellationToken cancellationToken) => service.GetAccountsAsync(cancellationToken);

    [HttpGet("{id:int}")]
    public Task<AccountDto> GetAccount(int id, CancellationToken cancellationToken) => service.GetAccountAsync(id, cancellationToken);

    [HttpGet("{id:int}/transactions")]
    public Task<IReadOnlyList<TransactionDto>> GetTransactions(int id, CancellationToken cancellationToken)
        => service.GetTransactionsAsync(id, cancellationToken);
}
