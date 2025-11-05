using Amazon.DynamoDBv2;
using Everse.TechnicalTest.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TechnicalTest.Application.Interfaces;
using TechnicalTest.Infrastructure.Repositories;
using TechnicalTest.Infrastructure.Services;

namespace TechnicalTest.Infrastructure
{
    public static class InfrastructureServices
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services, 
            IConfiguration configuration)
        {
            // For now, we only use the in-memory repository so the API works locally
            services.AddSingleton<IProjectRepository, InMemoryProjectRepository>();

            // If we were deploying to AWS, we could use DynamoDB by uncommenting these lines
            //services.AddSingleton<IAmazonDynamoDB>(new AmazonDynamoDBClient());
            //services.AddScoped<IProjectRepository, DynamoDbProjectRepository>();
            
            services.AddScoped<IAuthService, JwtAuthService>();
            services.AddHostedService<Worker>();
            
            return services;
        }
    }
}