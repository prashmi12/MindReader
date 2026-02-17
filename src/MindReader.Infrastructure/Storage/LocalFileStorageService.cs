using MindReader.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MindReader.Infrastructure.Storage;

public class LocalFileStorageOptions
{
    public const string SectionName = "FileStorage";
    public string BasePath { get; set; } = "uploads";
}

/// <summary>
/// Local filesystem implementation for Phase 1.
/// Swap to Azure Blob Storage in production via DI.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly ILogger<LocalFileStorageService> _logger;

    public LocalFileStorageService(IOptions<LocalFileStorageOptions> options, ILogger<LocalFileStorageService> logger)
    {
        _basePath = Path.GetFullPath(options.Value.BasePath);
        _logger = logger;

        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
            _logger.LogInformation("Created local file storage directory: {BasePath}", _basePath);
        }
    }

    public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType, CancellationToken ct = default)
    {
        // Organize files: books/{year}/{month}/{guid}_{originalName}
        var now = DateTime.UtcNow;
        var directory = Path.Combine(_basePath, "books", now.Year.ToString(), now.Month.ToString("D2"));
        Directory.CreateDirectory(directory);

        var safeFileName = SanitizeFileName(fileName);
        var storedName = $"{Guid.NewGuid():N}_{safeFileName}";
        var fullPath = Path.Combine(directory, storedName);

        await using var fileStreamOut = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await fileStream.CopyToAsync(fileStreamOut, ct);

        // Return relative path for storage in DB
        var relativePath = Path.GetRelativePath(_basePath, fullPath);
        _logger.LogInformation("File uploaded: {RelativePath} ({ContentType})", relativePath, contentType);

        return relativePath;
    }

    public async Task<Stream> DownloadFileAsync(string filePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, filePath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"File not found: {filePath}");

        var memoryStream = new MemoryStream();
        await using var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        await fileStream.CopyToAsync(memoryStream, ct);
        memoryStream.Position = 0;

        return memoryStream;
    }

    public Task DeleteFileAsync(string filePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, filePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("File deleted: {FilePath}", filePath);
        }

        return Task.CompletedTask;
    }

    public Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, filePath);
        return Task.FromResult(File.Exists(fullPath));
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
        return sanitized.Length > 200 ? sanitized[..200] : sanitized;
    }
}
