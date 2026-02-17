using MindReader.Domain.Entities;

namespace MindReader.Application.DTOs;

public record BookDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? CoverImageUrl { get; init; }
    public string? Genre { get; init; }
    public string? Language { get; init; }
    public int TotalPages { get; init; }
    public long FileSizeBytes { get; init; }
    public string OriginalFileName { get; init; } = string.Empty;
    public string FileType { get; init; } = string.Empty;
    public string FilePath { get; init; } = string.Empty;
    public BookProcessingStatus ProcessingStatus { get; init; }
    public string Status => ProcessingStatus.ToString();
    public string? ProcessingError { get; init; }
    public DateTime? ProcessedAt { get; init; }
    public DateTime? UploadedAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public int ChunkCount { get; init; }

    public static BookDto FromEntity(Book book, int chunkCount = 0) => new()
    {
        Id = book.Id,
        Title = book.Title,
        Author = book.Author,
        Description = book.Description,
        CoverImageUrl = book.CoverImageUrl,
        Genre = book.Genre,
        Language = book.Language,
        TotalPages = book.TotalPages,
        FileSizeBytes = book.FileSizeBytes,
        OriginalFileName = book.OriginalFileName,
        FileType = book.FileType,
        FilePath = book.BlobStoragePath,
        ProcessingStatus = book.ProcessingStatus,
        ProcessingError = book.ProcessingError,
        ProcessedAt = book.ProcessedAt,
        UploadedAt = book.UploadedAt,
        CreatedAt = book.CreatedAt,
        ChunkCount = chunkCount
    };
}

/// <summary>
/// Response returned after a successful book upload.
/// </summary>
public record UploadBookResponse
{
    public Guid Id { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public record BookListResponse
{
    public IReadOnlyList<BookDto> Books { get; init; } = [];
    public int TotalCount { get; init; }
}
