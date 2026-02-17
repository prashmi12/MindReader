using Microsoft.Extensions.Logging;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;

namespace MindReader.Infrastructure.TextExtraction;

/// <summary>
/// Orchestrates the full book processing pipeline:
/// 1. Download file from storage
/// 2. Extract text (PDF/EPUB)
/// 3. Chunk text with overlap
/// 4. Store chunks in DB
/// 5. Generate embeddings (Phase 3)
/// 6. Index for vector search (Phase 3)
/// 7. Update book processing status
/// </summary>
public class BookProcessingService : IBookProcessingService
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<BookChunk> _chunkRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFileStorageService _fileStorage;
    private readonly IEnumerable<ITextExtractionService> _extractors;
    private readonly ITextChunkingService _chunkingService;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchService _vectorSearch;
    private readonly ILogger<BookProcessingService> _logger;

    public BookProcessingService(
        IRepository<Book> bookRepository,
        IRepository<BookChunk> chunkRepository,
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage,
        IEnumerable<ITextExtractionService> extractors,
        ITextChunkingService chunkingService,
        IEmbeddingService embeddingService,
        IVectorSearchService vectorSearch,
        ILogger<BookProcessingService> logger)
    {
        _bookRepository = bookRepository;
        _chunkRepository = chunkRepository;
        _unitOfWork = unitOfWork;
        _fileStorage = fileStorage;
        _extractors = extractors;
        _chunkingService = chunkingService;
        _embeddingService = embeddingService;
        _vectorSearch = vectorSearch;
        _logger = logger;
    }

    public async Task ProcessBookAsync(Guid bookId, CancellationToken ct = default)
    {
        var book = await _bookRepository.GetByIdAsync(bookId, ct)
            ?? throw new InvalidOperationException($"Book not found: {bookId}");

        _logger.LogInformation("Starting processing for book: {BookId} - {Title} ({FileType})",
            book.Id, book.Title, book.FileType);

        try
        {
            // Step 1: Update status to Extracting
            book.ProcessingStatus = BookProcessingStatus.Extracting;
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            // Step 2: Download the file
            using var fileStream = await _fileStorage.DownloadFileAsync(book.BlobStoragePath, ct);

            // Step 3: Find the right extractor
            var extractor = _extractors.FirstOrDefault(e =>
                e.SupportedFileType.Equals(book.FileType, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"No text extractor found for file type: {book.FileType}");

            // Step 4: Extract text
            var extractionResult = await extractor.ExtractTextAsync(fileStream, ct);
            _logger.LogInformation("Extracted {PageCount} pages, {CharCount} characters from {Title}",
                extractionResult.TotalPages, extractionResult.FullText.Length, book.Title);

            // Update page count if we got a better value
            if (extractionResult.TotalPages > 0)
            {
                book.TotalPages = extractionResult.TotalPages;
            }

            // Step 5: Update status to Chunking
            book.ProcessingStatus = BookProcessingStatus.Chunking;
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            // Step 6: Chunk the text
            var chunks = _chunkingService.ChunkText(extractionResult);
            _logger.LogInformation("Created {ChunkCount} chunks for {Title}", chunks.Count, book.Title);

            // Step 7: Delete existing chunks (in case of reprocessing)
            var existingChunks = await _chunkRepository.FindAsync(c => c.BookId == bookId, ct);
            foreach (var existingChunk in existingChunks)
            {
                await _chunkRepository.DeleteAsync(existingChunk, ct);
            }

            // Step 8: Store new chunks
            var bookChunks = chunks.Select(c => new BookChunk
            {
                BookId = bookId,
                ChunkIndex = c.ChunkIndex,
                Content = c.Content,
                StartPage = c.StartPage,
                EndPage = c.EndPage,
                TokenCount = c.TokenCount,
                ChapterTitle = c.ChapterTitle,
                IsEmbedded = false
            }).ToList();

            await _chunkRepository.AddRangeAsync(bookChunks, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            // Step 9: Generate embeddings (Phase 3)
            book.ProcessingStatus = BookProcessingStatus.Embedding;
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            _logger.LogInformation("Generating embeddings for {ChunkCount} chunks of {Title}",
                bookChunks.Count, book.Title);

            var texts = bookChunks.Select(c => c.Content).ToList();
            var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts, ct);

            // Step 10: Index chunks for vector search
            book.ProcessingStatus = BookProcessingStatus.Indexing;
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            var documents = bookChunks.Zip(embeddings, (chunk, embedding) =>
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

            // Step 11: Mark as completed
            book.ProcessingStatus = BookProcessingStatus.Completed;
            book.ProcessedAt = DateTime.UtcNow;
            book.ProcessingError = null;
            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Book processing completed: {BookId} - {Title} ({ChunkCount} chunks)",
                book.Id, book.Title, bookChunks.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to process book: {BookId} - {Title}", book.Id, book.Title);

            book.ProcessingStatus = BookProcessingStatus.Failed;
            book.ProcessingError = ex.Message.Length > 4000
                ? ex.Message[..4000]
                : ex.Message;

            await _bookRepository.UpdateAsync(book, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            throw;
        }
    }
}
