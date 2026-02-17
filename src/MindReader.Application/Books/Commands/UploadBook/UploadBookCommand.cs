using MediatR;
using MindReader.Application.DTOs;

namespace MindReader.Application.Books.Commands.UploadBook;

public record UploadBookCommand : IRequest<UploadBookResponse>
{
    public required string Title { get; init; }
    public required string Author { get; init; }
    public string? Description { get; init; }
    public string? Genre { get; init; }
    public string? Language { get; init; }

    /// <summary>
    /// The file stream for the uploaded book.
    /// </summary>
    public required Stream FileStream { get; init; }

    /// <summary>
    /// Original file name (e.g., "book.pdf").
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// MIME type (e.g., "application/pdf").
    /// </summary>
    public required string ContentType { get; init; }

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long FileSizeBytes { get; init; }
}
