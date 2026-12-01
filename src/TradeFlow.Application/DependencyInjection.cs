using Microsoft.Extensions.DependencyInjection;

namespace TradeFlow.Application
{
    /// <summary>
    /// Provides dependency injection registrations
    /// for the Application Layer.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddMediatR(configuration =>
            {
                configuration.RegisterServicesFromAssembly(
                    typeof(DependencyInjection).Assembly);
            });

            return services;
        }
    }
}