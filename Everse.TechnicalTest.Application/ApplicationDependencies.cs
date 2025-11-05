using Microsoft.Extensions.DependencyInjection;
using TechnicalTest.Application.Interfaces;
using TechnicalTest.Application.Services;

namespace TechnicalTest.Application
{
    public static class ApplicationDependencies
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<IProjectService, ProjectService>();       
            return services;
        }
    }
}