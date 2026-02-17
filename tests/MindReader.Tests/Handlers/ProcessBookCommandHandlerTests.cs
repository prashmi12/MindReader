using FluentAssertions;
using Microsoft.Extensions.Logging;
using MindReader.Application.Books.Commands.ProcessBook;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using Moq;
using System.Linq.Expressions;

namespace MindReader.Tests.Handlers;

public class ProcessBookCommandHandlerTests
{
    private readonly Mock<IBookProcessingService> _processingServiceMock = new();
    private readonly Mock<IRepository<Book>> _bookRepoMock = new();
    private readonly Mock<IRepository<BookChunk>> _chunkRepoMock = new();
    private readonly Mock<ILogger<ProcessBookCommandHandler>> _loggerMock = new();
    private readonly ProcessBookCommandHandler _handler;

    public ProcessBookCommandHandlerTests()
    {
        _handler = new ProcessBookCommandHandler(
            _processingServiceMock.Object,
            _bookRepoMock.Object,
            _chunkRepoMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_BookNotFound_ThrowsKeyNotFoundException()
    {
        _bookRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var command = new ProcessBookCommand(Guid.NewGuid());

        await _handler.Invoking(h => h.Handle(command, CancellationToken.None))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Handle_AlreadyProcessedBook_ReturnsExistingChunkCount()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Test Book",
            ProcessingStatus = BookProcessingStatus.Completed,
            FileType = "pdf",
            OriginalFileName = "test.pdf",
            ContentHash = "hash123"
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        _chunkRepoMock
            .Setup(r => r.CountAsync(It.IsAny<Expression<Func<BookChunk, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(42);

        var result = await _handler.Handle(new ProcessBookCommand(bookId), CancellationToken.None);

        result.Status.Should().Be("Completed");
        result.ChunkCount.Should().Be(42);
        result.Message.Should().Contain("already been processed");

        // Should NOT call processing service
        _processingServiceMock.Verify(
            s => s.ProcessBookAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_UploadedBook_ProcessesAndReturnsChunkCount()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Test Book",
            ProcessingStatus = BookProcessingStatus.Uploaded,
            FileType = "pdf",
            OriginalFileName = "test.pdf",
            ContentHash = "hash123"
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        _processingServiceMock
            .Setup(s => s.ProcessBookAsync(bookId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _chunkRepoMock
            .Setup(r => r.CountAsync(It.IsAny<Expression<Func<BookChunk, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(25);

        var result = await _handler.Handle(new ProcessBookCommand(bookId), CancellationToken.None);

        result.BookId.Should().Be(bookId);
        result.Status.Should().Be("Completed");
        result.ChunkCount.Should().Be(25);
        result.Message.Should().Contain("25 chunks");

        _processingServiceMock.Verify(
            s => s.ProcessBookAsync(bookId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_FailedBook_CanBeReprocessed()
    {
        var bookId = Guid.NewGuid();
        var book = new Book
        {
            Id = bookId,
            Title = "Test Book",
            ProcessingStatus = BookProcessingStatus.Failed,
            ProcessingError = "Previous error",
            FileType = "pdf",
            OriginalFileName = "test.pdf",
            ContentHash = "hash123"
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        _processingServiceMock
            .Setup(s => s.ProcessBookAsync(bookId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _chunkRepoMock
            .Setup(r => r.CountAsync(It.IsAny<Expression<Func<BookChunk, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10);

        var result = await _handler.Handle(new ProcessBookCommand(bookId), CancellationToken.None);

        result.Status.Should().Be("Completed");
        result.ChunkCount.Should().Be(10);

        _processingServiceMock.Verify(
            s => s.ProcessBookAsync(bookId, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
