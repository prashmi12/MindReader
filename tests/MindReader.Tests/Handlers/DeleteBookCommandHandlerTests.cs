using FluentAssertions;
using Microsoft.Extensions.Logging;
using MindReader.Application.Books.Commands.DeleteBook;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using Moq;

namespace MindReader.Tests.Handlers;

public class DeleteBookCommandHandlerTests
{
    private readonly Mock<IRepository<Book>> _bookRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IFileStorageService> _fileStorageMock = new();
    private readonly Mock<ILogger<DeleteBookCommandHandler>> _loggerMock = new();
    private readonly DeleteBookCommandHandler _handler;

    public DeleteBookCommandHandlerTests()
    {
        _handler = new DeleteBookCommandHandler(
            _bookRepoMock.Object,
            _unitOfWorkMock.Object,
            _fileStorageMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingBook_DeletesFileAndDbRecord()
    {
        var book = new Book
        {
            Id = Guid.NewGuid(),
            Title = "Test Book",
            BlobStoragePath = "books/2026/02/abc_test.pdf",
            FileType = "pdf",
            OriginalFileName = "test.pdf",
            ContentHash = "hash123"
        };

        _bookRepoMock
            .Setup(r => r.GetByIdAsync(book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _handler.Handle(new DeleteBookCommand(book.Id), CancellationToken.None);

        result.Should().BeTrue();

        _fileStorageMock.Verify(
            s => s.DeleteFileAsync(book.BlobStoragePath, It.IsAny<CancellationToken>()),
            Times.Once);

        _bookRepoMock.Verify(
            r => r.DeleteAsync(book, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistentBook_ReturnsFalse()
    {
        _bookRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var result = await _handler.Handle(new DeleteBookCommand(Guid.NewGuid()), CancellationToken.None);

        result.Should().BeFalse();

        _fileStorageMock.Verify(
            s => s.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
