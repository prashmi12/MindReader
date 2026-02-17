using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MindReader.Domain.Interfaces;
using MindReader.Infrastructure.Data;
using MindReader.Infrastructure.Repositories;
using MindReader.Infrastructure.Storage;

namespace MindReader.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // EF Core - SQL Server
        services.AddDbContext<MindReaderDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MindReaderDb"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(MindReaderDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(3);
                }));

        // Repositories
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // File Storage (local for Phase 1)
        services.Configure<LocalFileStorageOptions>(configuration.GetSection(LocalFileStorageOptions.SectionName));
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        return services;
    }
}
