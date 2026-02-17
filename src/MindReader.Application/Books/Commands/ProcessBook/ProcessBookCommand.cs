using MediatR;

namespace MindReader.Application.Books.Commands.ProcessBook;

/// <summary>
/// Command to trigger text extraction and chunking for a book.
/// </summary>
public record ProcessBookCommand(Guid BookId) : IRequest<ProcessBookResponse>;

public record ProcessBookResponse
{
    public Guid BookId { get; init; }
    public string Status { get; init; } = string.Empty;
    public int ChunkCount { get; init; }
    public string Message { get; init; } = string.Empty;
}
