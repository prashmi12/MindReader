using FluentAssertions;
using Microsoft.Extensions.Logging;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using MindReader.Infrastructure.TextExtraction;
using Moq;
using System.Linq.Expressions;

namespace MindReader.Tests.Handlers;

public class BookProcessingServiceTests
{
    private readonly Mock<IRepository<Book>> _bookRepoMock = new();
    private readonly Mock<IRepository<BookChunk>> _chunkRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IFileStorageService> _fileStorageMock = new();
    private readonly Mock<ITextExtractionService> _extractorMock = new();
    private readonly Mock<ITextChunkingService> _chunkingMock = new();
    private readonly Mock<IEmbeddingService> _embeddingMock = new();
    private readonly Mock<IVectorSearchService> _vectorSearchMock = new();
    private readonly Mock<ILogger<BookProcessingService>> _loggerMock = new();
    private readonly BookProcessingService _service;

    public BookProcessingServiceTests()
    {
        _extractorMock.Setup(e => e.SupportedFileType).Returns("pdf");

        // Default: embedding returns a dummy vector for each text
        _embeddingMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<string> texts, CancellationToken _) =>
                texts.Select(_ => new float[] { 0.1f, 0.2f, 0.3f }).ToList());

        _service = new BookProcessingService(
            _bookRepoMock.Object,
            _chunkRepoMock.Object,
            _unitOfWorkMock.Object,
            _fileStorageMock.Object,
            new[] { _extractorMock.Object },
            _chunkingMock.Object,
            _embeddingMock.Object,
            _vectorSearchMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessBookAsync_BookNotFound_Throws()
    {
        _bookRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        await _service.Invoking(s => s.ProcessBookAsync(Guid.NewGuid()))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not found*");
    }

    [Fact]
    public async Task ProcessBookAsync_ValidPdf_ExtractsAndChunks()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Test PDF",
            FileType = "pdf",
            BlobStoragePath = "books/test.pdf",
            OriginalFileName = "test.pdf",
            ContentHash = "hash",
            ProcessingStatus = BookProcessingStatus.Uploaded
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var fileStream = new MemoryStream(new byte[100]);
        _fileStorageMock
            .Setup(s => s.DownloadFileAsync(book.BlobStoragePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileStream);

        var extractionResult = new ExtractionResult
        {
            Pages = [new ExtractedPage(1, "Hello world of testing")],
            TotalPages = 1,
            FullText = "Hello world of testing"
        };

        _extractorMock
            .Setup(e => e.ExtractTextAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(extractionResult);

        var textChunks = new List<TextChunk>
        {
            new() { ChunkIndex = 0, Content = "Hello world of testing", StartPage = 1, EndPage = 1, TokenCount = 6 }
        };

        _chunkingMock
            .Setup(c => c.ChunkText(extractionResult, null))
            .Returns(textChunks);

        _chunkRepoMock
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<BookChunk, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BookChunk>());

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await _service.ProcessBookAsync(bookId);

        // Verify chunks were stored
        _chunkRepoMock.Verify(
            r => r.AddRangeAsync(It.Is<IEnumerable<BookChunk>>(chunks =>
                chunks.Count() == 1 &&
                chunks.First().BookId == bookId &&
                chunks.First().Content == "Hello world of testing"),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Verify book status was updated to Completed
        _bookRepoMock.Verify(
            r => r.UpdateAsync(It.Is<Book>(b =>
                b.ProcessingStatus == BookProcessingStatus.Completed),
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ProcessBookAsync_ExtractionFails_SetsFailedStatus()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Bad PDF",
            FileType = "pdf",
            BlobStoragePath = "books/bad.pdf",
            OriginalFileName = "bad.pdf",
            ContentHash = "hash",
            ProcessingStatus = BookProcessingStatus.Uploaded
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var fileStream = new MemoryStream(new byte[100]);
        _fileStorageMock
            .Setup(s => s.DownloadFileAsync(book.BlobStoragePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fileStream);

        _extractorMock
            .Setup(e => e.ExtractTextAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Corrupt PDF file"));

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await _service.Invoking(s => s.ProcessBookAsync(bookId))
            .Should().ThrowAsync<Exception>()
            .WithMessage("Corrupt PDF file");

        // Verify status set to Failed
        _bookRepoMock.Verify(
            r => r.UpdateAsync(It.Is<Book>(b =>
                b.ProcessingStatus == BookProcessingStatus.Failed &&
                b.ProcessingError == "Corrupt PDF file"),
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ProcessBookAsync_UnsupportedFileType_Throws()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Word Doc",
            FileType = "docx",
            BlobStoragePath = "books/doc.docx",
            OriginalFileName = "doc.docx",
            ContentHash = "hash",
            ProcessingStatus = BookProcessingStatus.Uploaded
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        _fileStorageMock
            .Setup(s => s.DownloadFileAsync(book.BlobStoragePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream());

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await _service.Invoking(s => s.ProcessBookAsync(bookId))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No text extractor*docx*");
    }

    [Fact]
    public async Task ProcessBookAsync_Reprocessing_DeletesExistingChunks()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Reprocess Book",
            FileType = "pdf",
            BlobStoragePath = "books/reprocess.pdf",
            OriginalFileName = "reprocess.pdf",
            ContentHash = "hash",
            ProcessingStatus = BookProcessingStatus.Failed
        };

        var existingChunks = new List<BookChunk>
        {
            new() { Id = Guid.NewGuid(), BookId = bookId, Content = "old chunk 1" },
            new() { Id = Guid.NewGuid(), BookId = bookId, Content = "old chunk 2" }
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        _fileStorageMock
            .Setup(s => s.DownloadFileAsync(book.BlobStoragePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream());

        _extractorMock
            .Setup(e => e.ExtractTextAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExtractionResult { Pages = [new ExtractedPage(1, "new text")], TotalPages = 1, FullText = "new text" });

        _chunkingMock
            .Setup(c => c.ChunkText(It.IsAny<ExtractionResult>(), null))
            .Returns(new List<TextChunk> { new() { ChunkIndex = 0, Content = "new text", StartPage = 1, EndPage = 1, TokenCount = 2 } });

        _chunkRepoMock
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<BookChunk, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingChunks);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await _service.ProcessBookAsync(bookId);

        // Verify old chunks were deleted
        _chunkRepoMock.Verify(
            r => r.DeleteAsync(It.IsAny<BookChunk>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));

        // Verify new chunks were added
        _chunkRepoMock.Verify(
            r => r.AddRangeAsync(It.IsAny<IEnumerable<BookChunk>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
