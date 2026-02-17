using MediatR;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Queries.GetBookChunks;

public class GetBookChunksQueryHandler : IRequestHandler<GetBookChunksQuery, BookChunksResponse?>
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<BookChunk> _chunkRepository;

    public GetBookChunksQueryHandler(
        IRepository<Book> bookRepository,
        IRepository<BookChunk> chunkRepository)
    {
        _bookRepository = bookRepository;
        _chunkRepository = chunkRepository;
    }

    public async Task<BookChunksResponse?> Handle(GetBookChunksQuery request, CancellationToken cancellationToken)
    {
        var book = await _bookRepository.GetByIdAsync(request.BookId, cancellationToken);
        if (book is null) return null;

        var chunks = await _chunkRepository.FindAsync(
            c => c.BookId == request.BookId, cancellationToken);

        var orderedChunks = chunks
            .OrderBy(c => c.ChunkIndex)
            .Select(BookChunkDto.FromEntity)
            .ToList();

        return new BookChunksResponse
        {
            BookId = request.BookId,
            Chunks = orderedChunks,
            TotalChunks = orderedChunks.Count,
            TotalTokens = orderedChunks.Sum(c => c.TokenCount)
        };
    }
}
