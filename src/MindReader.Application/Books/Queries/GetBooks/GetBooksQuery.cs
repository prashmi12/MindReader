using MediatR;
using MindReader.Application.DTOs;

namespace MindReader.Application.Books.Queries.GetBooks;

public record GetBooksQuery : IRequest<BookListResponse>;
