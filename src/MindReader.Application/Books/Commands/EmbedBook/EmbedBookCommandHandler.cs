using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Application.Books.Commands.EmbedBook;

public class EmbedBookCommandHandler : IRequestHandler<EmbedBookCommand, EmbedBookResponse>
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<BookChunk> _chunkRepository;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchService _vectorSearch;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<EmbedBookCommandHandler> _logger;

    public EmbedBookCommandHandler(
        IRepository<Book> bookRepository,
        IRepository<BookChunk> chunkRepository,
        IEmbeddingService embeddingService,
        IVectorSearchService vectorSearch,
        IUnitOfWork unitOfWork,
        ILogger<EmbedBookCommandHandler> logger)
    {
        _bookRepository = bookRepository;
        _chunkRepository = chunkRepository;
        _embeddingService = embeddingService;
        _vectorSearch = vectorSearch;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<EmbedBookResponse> Handle(EmbedBookCommand request, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();

        var book = await _bookRepository.GetByIdAsync(request.BookId, ct)
            ?? throw new KeyNotFoundException($"Book not found: {request.BookId}");

        if (book.ProcessingStatus != BookProcessingStatus.Completed &&
            book.ProcessingStatus != BookProcessingStatus.Embedding)
        {
            throw new InvalidOperationException(
                $"Book must be processed before embedding. Current status: {book.ProcessingStatus}");
        }

        _logger.LogInformation("Starting embedding for book: {BookId} - {Title}", book.Id, book.Title);

        // Update status
        book.ProcessingStatus = BookProcessingStatus.Embedding;
        await _bookRepository.UpdateAsync(book, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        try
        {
            // Get un-embedded chunks
            var allChunks = await _chunkRepository.FindAsync(c => c.BookId == request.BookId, ct);
            var unembeddedChunks = allChunks.Where(c => !c.IsEmbedded).OrderBy(c => c.ChunkIndex).ToList();

            _logger.LogInformation("Found {Unembedded} un-embedded chunks out of {Total} total",
                unembeddedChunks.Count, allChunks.Count);

            if (unembeddedChunks.Count > 0)
            {
                // Generate embeddings in batch
                var texts = unembeddedChunks.Select(c => c.Content).ToList();
                var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts, ct);

                // Index all chunks with their embeddings
                var documents = unembeddedChunks.Zip(embeddings, (chunk, embedding) =>
                    new VectorDocument(
                        chunk.Id,
                        chunk.BookId,
                        chunk.Content,
                        embedding,
                        chunk.ChunkIndex,
                        chunk.StartPage,
                        chunk.EndPage,
                        chunk.ChapterTitle))
                    .ToList();

                await _vectorSearch.IndexChunksAsync(documents, ct);
            }

            // Update status to completed
            book.ProcessingStatus = BookProcessingStatus.Completed;
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            sw.Stop();

            _logger.LogInformation(
                "Embedding completed for {BookId} - {Title}: {Embedded} chunks in {ElapsedMs}ms",
                book.Id, book.Title, unembeddedChunks.Count, sw.ElapsedMilliseconds);

            return new EmbedBookResponse
            {
                BookId = book.Id,
                ChunksEmbedded = unembeddedChunks.Count,
                TotalChunks = allChunks.Count,
                ElapsedMs = sw.ElapsedMilliseconds
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to embed book: {BookId}", book.Id);

            book.ProcessingStatus = BookProcessingStatus.Failed;
            book.ProcessingError = $"Embedding failed: {(ex.Message.Length > 4000 ? ex.Message[..4000] : ex.Message)}";
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            throw;
        }
    }
}
