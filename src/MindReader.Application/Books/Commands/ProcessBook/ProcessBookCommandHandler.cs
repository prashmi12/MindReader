using MediatR;
using Microsoft.Extensions.Logging;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Commands.ProcessBook;

public class ProcessBookCommandHandler : IRequestHandler<ProcessBookCommand, ProcessBookResponse>
{
    private readonly IBookProcessingService _processingService;
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<BookChunk> _chunkRepository;
    private readonly ILogger<ProcessBookCommandHandler> _logger;

    public ProcessBookCommandHandler(
        IBookProcessingService processingService,
        IRepository<Book> bookRepository,
        IRepository<BookChunk> chunkRepository,
        ILogger<ProcessBookCommandHandler> logger)
    {
        _processingService = processingService;
        _bookRepository = bookRepository;
        _chunkRepository = chunkRepository;
        _logger = logger;
    }

    public async Task<ProcessBookResponse> Handle(ProcessBookCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing book: {BookId}", request.BookId);

        // Verify book exists
        var book = await _bookRepository.GetByIdAsync(request.BookId, cancellationToken)
            ?? throw new KeyNotFoundException($"Book not found: {request.BookId}");

        // Don't reprocess if already completed (unless explicitly requested)
        if (book.ProcessingStatus == BookProcessingStatus.Completed)
        {
            var existingCount = await _chunkRepository.CountAsync(
                c => c.BookId == request.BookId, cancellationToken);

            return new ProcessBookResponse
            {
                BookId = book.Id,
                Status = book.ProcessingStatus.ToString(),
                ChunkCount = existingCount,
                Message = "Book has already been processed"
            };
        }

        // Run the processing pipeline
        await _processingService.ProcessBookAsync(request.BookId, cancellationToken);

        // Get final chunk count
        var chunkCount = await _chunkRepository.CountAsync(
            c => c.BookId == request.BookId, cancellationToken);

        return new ProcessBookResponse
        {
            BookId = book.Id,
            Status = BookProcessingStatus.Completed.ToString(),
            ChunkCount = chunkCount,
            Message = $"Book processed successfully. {chunkCount} chunks created."
        };
    }
}
