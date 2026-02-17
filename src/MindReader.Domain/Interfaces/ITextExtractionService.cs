namespace MindReader.Domain.Interfaces;

/// <summary>
/// Result of extracting text from a single page/section of a book.
/// </summary>
public record ExtractedPage(int PageNumber, string Text, string? ChapterTitle = null);

/// <summary>
/// Result of extracting all text from a book file.
/// </summary>
public record ExtractionResult
{
    public IReadOnlyList<ExtractedPage> Pages { get; init; } = [];
    public int TotalPages { get; init; }
    public string FullText { get; init; } = string.Empty;
}

/// <summary>
/// Extracts text content from book files (PDF, EPUB).
/// </summary>
public interface ITextExtractionService
{
    /// <summary>
    /// Supported file type (e.g., "pdf", "epub").
    /// </summary>
    string SupportedFileType { get; }

    /// <summary>
    /// Extract all text from the given file stream.
    /// </summary>
    Task<ExtractionResult> ExtractTextAsync(Stream fileStream, CancellationToken ct = default);
}
