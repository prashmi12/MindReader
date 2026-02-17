using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MindReader.Domain.Interfaces;
using MindReader.Infrastructure.Data;
using MindReader.Infrastructure.Embeddings;
using MindReader.Infrastructure.Repositories;
using MindReader.Infrastructure.Storage;
using MindReader.Infrastructure.TextExtraction;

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

        // Text Extraction (Phase 2)
        services.AddScoped<ITextExtractionService, PdfTextExtractor>();
        services.AddScoped<ITextExtractionService, EpubTextExtractor>();
        services.AddScoped<ITextChunkingService, TextChunkingService>();
        services.AddScoped<IBookProcessingService, BookProcessingService>();

        // Embeddings & Vector Search (Phase 3)
        services.Configure<AzureOpenAIEmbeddingOptions>(configuration.GetSection(AzureOpenAIEmbeddingOptions.SectionName));
        services.AddScoped<IEmbeddingService, AzureOpenAIEmbeddingService>();
        services.AddScoped<IVectorSearchService, SqlVectorSearchService>();

        return services;
    }
}
