using ATM.Application.DTOs;
using ATM.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.Controllers;

[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController(IAtmService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<TransactionDto>> GetTransactions(CancellationToken cancellationToken)
        => service.GetTransactionsAsync(null, cancellationToken);

    [HttpPost("deposit")]
    public async Task<ActionResult<TransactionDto>> Deposit(AccountAmountRequest request, CancellationToken cancellationToken)
        => Ok(await service.DepositAsync(request, cancellationToken));

    [HttpPost("withdraw")]
    public async Task<ActionResult<TransactionDto>> Withdraw(AccountAmountRequest request, CancellationToken cancellationToken)
        => Ok(await service.WithdrawAsync(request, cancellationToken));

    [HttpPost("transfer")]
    public async Task<ActionResult<TransactionDto>> Transfer(TransferRequest request, CancellationToken cancellationToken)
        => Ok(await service.TransferAsync(request, cancellationToken));
}
