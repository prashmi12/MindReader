namespace MindReader.Domain.Interfaces;

/// <summary>
/// Orchestrates the full book processing pipeline:
/// download file → extract text → chunk → store chunks in DB.
/// </summary>
public interface IBookProcessingService
{
    /// <summary>
    /// Process a book: extract text, chunk it, and persist chunks.
    /// </summary>
    Task ProcessBookAsync(Guid bookId, CancellationToken ct = default);
}
