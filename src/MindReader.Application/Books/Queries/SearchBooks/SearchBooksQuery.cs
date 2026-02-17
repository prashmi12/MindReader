using MediatR;
using MindReader.Application.DTOs;

namespace MindReader.Application.Books.Queries.SearchBooks;

/// <summary>
/// Semantic search across all book chunks.
/// </summary>
public record SearchBooksQuery : IRequest<SearchResponse>
{
    public string Query { get; init; } = string.Empty;
    public int TopK { get; init; } = 5;

    /// <summary>
    /// Optional: filter to a specific book.
    /// </summary>
    public Guid? BookId { get; init; }
}
