using MediatR;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Queries.GetBookById;

public class GetBookByIdQueryHandler : IRequestHandler<GetBookByIdQuery, BookDto?>
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<BookChunk> _chunkRepository;

    public GetBookByIdQueryHandler(
        IRepository<Book> bookRepository,
        IRepository<BookChunk> chunkRepository)
    {
        _bookRepository = bookRepository;
        _chunkRepository = chunkRepository;
    }

    public async Task<BookDto?> Handle(GetBookByIdQuery request, CancellationToken cancellationToken)
    {
        var book = await _bookRepository.GetByIdAsync(request.Id, cancellationToken);
        if (book is null) return null;

        var chunkCount = await _chunkRepository.CountAsync(
            c => c.BookId == book.Id, cancellationToken);

        return BookDto.FromEntity(book, chunkCount);
    }
}
