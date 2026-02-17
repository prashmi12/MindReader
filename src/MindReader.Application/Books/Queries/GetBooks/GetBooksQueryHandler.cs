using MediatR;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Queries.GetBooks;

public class GetBooksQueryHandler : IRequestHandler<GetBooksQuery, BookListResponse>
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<BookChunk> _chunkRepository;

    public GetBooksQueryHandler(
        IRepository<Book> bookRepository,
        IRepository<BookChunk> chunkRepository)
    {
        _bookRepository = bookRepository;
        _chunkRepository = chunkRepository;
    }

    public async Task<BookListResponse> Handle(GetBooksQuery request, CancellationToken cancellationToken)
    {
        var books = await _bookRepository.GetAllAsync(cancellationToken);
        var totalCount = await _bookRepository.CountAsync(ct: cancellationToken);

        var bookDtos = new List<BookDto>();
        foreach (var book in books.OrderByDescending(b => b.UploadedAt))
        {
            var chunkCount = await _chunkRepository.CountAsync(
                c => c.BookId == book.Id, cancellationToken);
            bookDtos.Add(BookDto.FromEntity(book, chunkCount));
        }

        return new BookListResponse
        {
            Books = bookDtos,
            TotalCount = totalCount
        };
    }
}
