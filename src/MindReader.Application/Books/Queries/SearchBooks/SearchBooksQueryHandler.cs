using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Queries.SearchBooks;

/// <summary>
/// Handles semantic search: generates an embedding for the query text,
/// then performs vector search across all indexed book chunks.
/// </summary>
public class SearchBooksQueryHandler : IRequestHandler<SearchBooksQuery, SearchResponse>
{
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchService _vectorSearch;
    private readonly IRepository<Book> _bookRepository;
    private readonly ILogger<SearchBooksQueryHandler> _logger;

    public SearchBooksQueryHandler(
        IEmbeddingService embeddingService,
        IVectorSearchService vectorSearch,
        IRepository<Book> bookRepository,
        ILogger<SearchBooksQueryHandler> logger)
    {
        _embeddingService = embeddingService;
        _vectorSearch = vectorSearch;
        _bookRepository = bookRepository;
        _logger = logger;
    }

    public async Task<SearchResponse> Handle(SearchBooksQuery request, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();

        _logger.LogInformation("Semantic search: \"{Query}\" (topK={TopK}, bookId={BookId})",
            request.Query, request.TopK, request.BookId);

        // Step 1: Generate embedding for the search query
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Query, ct);

        // Step 2: Vector search across indexed chunks
        var filter = request.BookId?.ToString();
        var searchResults = await _vectorSearch.SearchAsync(queryEmbedding, request.TopK, filter, ct);

        // Step 3: Enrich results with book metadata
        var bookIds = searchResults.Select(r => r.BookId).Distinct().ToList();
        var books = new Dictionary<Guid, Book>();
        foreach (var bookId in bookIds)
        {
            var book = await _bookRepository.GetByIdAsync(bookId, ct);
            if (book is not null)
                books[bookId] = book;
        }

        var results = searchResults.Select(r =>
        {
            books.TryGetValue(r.BookId, out var book);
            return new SearchResultDto
            {
                ChunkId = r.ChunkId,
                BookId = r.BookId,
                BookTitle = book?.Title ?? "Unknown",
                BookAuthor = book?.Author ?? "Unknown",
                Content = r.Content,
                Score = r.Score,
                StartPage = r.StartPage,
                EndPage = r.EndPage,
                ChapterTitle = r.ChapterTitle
            };
        }).ToList();

        sw.Stop();

        _logger.LogInformation("Search completed in {ElapsedMs}ms, found {Count} results",
            sw.ElapsedMilliseconds, results.Count);

        return new SearchResponse
        {
            Query = request.Query,
            TotalResults = results.Count,
            SearchTimeMs = sw.ElapsedMilliseconds,
            Results = results
        };
    }
}
