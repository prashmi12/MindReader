using MediatR;
using Microsoft.AspNetCore.Mvc;
using MindReader.Application.Books.Queries.SearchBooks;
using MindReader.Application.DTOs;

namespace MindReader.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<SearchController> _logger;

    public SearchController(IMediator mediator, ILogger<SearchController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Semantic search across all books.
    /// Returns the top K most relevant chunks matching the query.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(SearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] int topK = 5,
        [FromQuery] Guid? bookId = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { error = "Query parameter 'q' is required." });

        var query = new SearchBooksQuery
        {
            Query = q,
            TopK = topK,
            BookId = bookId
        };

        var result = await _mediator.Send(query, ct);
        return Ok(result);
    }
}
