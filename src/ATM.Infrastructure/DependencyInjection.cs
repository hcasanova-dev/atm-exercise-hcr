using ATM.Application.Interfaces;
using ATM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATM.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Atm") ?? "Data Source=atm.db";
        services.AddDbContext<AtmDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IAccountQueries, AccountQueries>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionQueries, TransactionQueries>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddSingleton<ITransactionMapper, TransactionMapper>();
        services.AddScoped<IAtmUnitOfWork, AtmUnitOfWork>();
        return services;
    }
}
