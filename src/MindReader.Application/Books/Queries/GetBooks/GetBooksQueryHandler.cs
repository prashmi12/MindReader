using MediatR;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Queries.GetBooks;

public class GetBooksQueryHandler : IRequestHandler<GetBooksQuery, BookListResponse>
{
    private readonly IRepository<Book> _bookRepository;

    public GetBooksQueryHandler(IRepository<Book> bookRepository)
    {
        _bookRepository = bookRepository;
    }

    public async Task<BookListResponse> Handle(GetBooksQuery request, CancellationToken cancellationToken)
    {
        var books = await _bookRepository.GetAllAsync(cancellationToken);
        var totalCount = await _bookRepository.CountAsync(ct: cancellationToken);

        return new BookListResponse
        {
            Books = books
                .OrderByDescending(b => b.UploadedAt)
                .Select(BookDto.FromEntity)
                .ToList(),
            TotalCount = totalCount
        };
    }
}
