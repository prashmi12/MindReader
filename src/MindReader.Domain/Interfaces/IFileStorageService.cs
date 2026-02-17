namespace MindReader.Domain.Interfaces;

/// <summary>
/// Abstraction for file storage (Azure Blob or local filesystem).
/// </summary>
public interface IFileStorageService
{
    Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType, CancellationToken ct = default);
    Task<Stream> DownloadFileAsync(string filePath, CancellationToken ct = default);
    Task DeleteFileAsync(string filePath, CancellationToken ct = default);
    Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default);
}
