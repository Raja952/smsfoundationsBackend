using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using sms.Application.Interfaces;
using sms.Domain.Entities;
using sms.Infrastructure.Data;
using sms.Infrastructure.Repositories;
using sms.Infrastructure.Services;

namespace sms.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)  // Make sure IConfiguration is here
        {
            // Register DbConnectionFactory with configuration
            services.AddSingleton<IDbConnectionFactory>(provider =>
                new SqlConnectionFactory(configuration));

            // Register repositories
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRegistrationRepository, RegistrationRepository>();
            services.AddScoped<IEmailService, EmailService>();

            return services;
        }
    }
}