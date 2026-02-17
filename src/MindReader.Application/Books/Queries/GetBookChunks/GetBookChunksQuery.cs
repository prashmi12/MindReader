using MediatR;
using MindReader.Application.DTOs;

namespace MindReader.Application.Books.Queries.GetBookChunks;

public record GetBookChunksQuery(Guid BookId) : IRequest<BookChunksResponse?>;
