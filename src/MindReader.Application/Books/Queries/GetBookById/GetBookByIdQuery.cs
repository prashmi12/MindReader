using MediatR;
using MindReader.Application.DTOs;

namespace MindReader.Application.Books.Queries.GetBookById;

public record GetBookByIdQuery(Guid Id) : IRequest<BookDto?>;
