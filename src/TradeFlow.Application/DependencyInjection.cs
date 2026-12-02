
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Common.Behaviors;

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

            var assembly = typeof(DependencyInjection).Assembly;

            services.AddValidatorsFromAssembly(assembly);

            services.AddMediatR(configuration =>
            {
                configuration.RegisterServicesFromAssembly(assembly);

                configuration.AddOpenBehavior(
                    typeof(LoggingBehavior<,>));

                configuration.AddOpenBehavior(
                    typeof(ValidationBehavior<,>));
            });

            return services;
        }
    }
}
