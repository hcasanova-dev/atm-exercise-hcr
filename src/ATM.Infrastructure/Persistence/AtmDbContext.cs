using ATM.Application.Interfaces;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence;

public sealed class AtmDbContext(DbContextOptions<AtmDbContext> options) : DbContext(options), IAtmDbContext
{
    public DbSet<BankAccount> Accounts => Set<BankAccount>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.Property(account => account.Balance).HasPrecision(18, 2);
            entity.HasIndex(account => account.AccountNumber).IsUnique();
        });
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            entity.HasOne(transaction => transaction.SourceAccount)
                .WithMany(account => account.SourceTransactions)
                .HasForeignKey(transaction => transaction.SourceAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(transaction => transaction.DestinationAccount)
                .WithMany(account => account.DestinationTransactions)
                .HasForeignKey(transaction => transaction.DestinationAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
