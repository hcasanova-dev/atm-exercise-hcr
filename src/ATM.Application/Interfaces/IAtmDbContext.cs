using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ATM.Application.Interfaces;

public interface IAtmDbContext
{
    DbSet<BankAccount> Accounts { get; }
    DbSet<Transaction> Transactions { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
