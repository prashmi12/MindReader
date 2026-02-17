using MediatR;

namespace MindReader.Application.Books.Commands.EmbedBook;

/// <summary>
/// Generate embeddings for all un-embedded chunks of a book and index them for search.
/// </summary>
public record EmbedBookCommand(Guid BookId) : IRequest<EmbedBookResponse>;

public record EmbedBookResponse
{
    public Guid BookId { get; init; }
    public int ChunksEmbedded { get; init; }
    public int TotalChunks { get; init; }
    public double ElapsedMs { get; init; }
}
