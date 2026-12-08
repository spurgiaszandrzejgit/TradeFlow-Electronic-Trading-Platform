
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Infrastructure.Persistence;
using TradeFlow.Infrastructure.Persistence.Repositories;

namespace TradeFlow.Infrastructure;

/// <summary>
/// Provides dependency injection registrations
/// for the Infrastructure Layer.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<TradeFlowDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
