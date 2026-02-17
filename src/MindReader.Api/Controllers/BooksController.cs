using MediatR;
using Microsoft.AspNetCore.Mvc;
using MindReader.Application.Books.Commands.DeleteBook;
using MindReader.Application.Books.Commands.EmbedBook;
using MindReader.Application.Books.Commands.ProcessBook;
using MindReader.Application.Books.Commands.UploadBook;
using MindReader.Application.Books.Queries.GetBookById;
using MindReader.Application.Books.Queries.GetBookChunks;
using MindReader.Application.Books.Queries.GetBooks;
using MindReader.Application.DTOs;

namespace MindReader.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<BooksController> _logger;

    public BooksController(IMediator mediator, ILogger<BooksController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Upload a new book (PDF or EPUB).
    /// </summary>
    [HttpPost("upload")]
    [RequestSizeLimit(20 * 1024 * 1024)] // 20 MB
    [ProducesResponseType(typeof(UploadBookResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Upload(
        [FromForm] string title,
        [FromForm] string author,
        [FromForm] string? description,
        [FromForm] string? genre,
        [FromForm] string? language,
        IFormFile file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });

        var command = new UploadBookCommand
        {
            Title = title,
            Author = author,
            Description = description,
            Genre = genre,
            Language = language,
            FileStream = file.OpenReadStream(),
            FileName = file.FileName,
            ContentType = file.ContentType,
            FileSizeBytes = file.Length
        };

        try
        {
            var result = await _mediator.Send(command, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get all books.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(BookListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _mediator.Send(new GetBooksQuery(), ct);
        return Ok(result);
    }

    /// <summary>
    /// Get a book by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var book = await _mediator.Send(new GetBookByIdQuery(id), ct);
        return book is null ? NotFound() : Ok(book);
    }

    /// <summary>
    /// Delete a book by ID.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _mediator.Send(new DeleteBookCommand(id), ct);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Process a book: extract text and create searchable chunks.
    /// </summary>
    [HttpPost("{id:guid}/process")]
    [ProducesResponseType(typeof(ProcessBookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Process(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _mediator.Send(new ProcessBookCommand(id), ct);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Book not found: {id}" });
        }
    }

    /// <summary>
    /// Get all chunks for a book.
    /// </summary>
    [HttpGet("{id:guid}/chunks")]
    [ProducesResponseType(typeof(BookChunksResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetChunks(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetBookChunksQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Generate embeddings for a processed book's chunks.
    /// </summary>
    [HttpPost("{id:guid}/embed")]
    [ProducesResponseType(typeof(EmbedBookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Embed(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _mediator.Send(new EmbedBookCommand(id), ct);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Book not found: {id}" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
