using MediatR;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Queries.GetBookById;

public class GetBookByIdQueryHandler : IRequestHandler<GetBookByIdQuery, BookDto?>
{
    private readonly IRepository<Book> _bookRepository;

    public GetBookByIdQueryHandler(IRepository<Book> bookRepository)
    {
        _bookRepository = bookRepository;
    }

    public async Task<BookDto?> Handle(GetBookByIdQuery request, CancellationToken cancellationToken)
    {
        var book = await _bookRepository.GetByIdAsync(request.Id, cancellationToken);
        return book is null ? null : BookDto.FromEntity(book);
    }
}
