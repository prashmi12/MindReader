using FluentAssertions;
using Microsoft.Extensions.Logging;
using MindReader.Application.Books.Commands.UploadBook;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using Moq;

namespace MindReader.Tests.Handlers;

public class UploadBookCommandHandlerTests
{
    private readonly Mock<IRepository<Book>> _bookRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IFileStorageService> _fileStorageMock = new();
    private readonly Mock<ILogger<UploadBookCommandHandler>> _loggerMock = new();
    private readonly UploadBookCommandHandler _handler;

    public UploadBookCommandHandlerTests()
    {
        _handler = new UploadBookCommandHandler(
            _bookRepoMock.Object,
            _unitOfWorkMock.Object,
            _fileStorageMock.Object,
            _loggerMock.Object);
    }

    private static UploadBookCommand CreateCommand(
        string title = "The Alchemist",
        string author = "Paulo Coelho",
        string fileName = "the-alchemist.pdf",
        string contentType = "application/pdf")
    {
        return new UploadBookCommand
        {
            Title = title,
            Author = author,
            FileName = fileName,
            ContentType = contentType,
            FileSizeBytes = 5 * 1024 * 1024,
            FileStream = new MemoryStream(new byte[100])
        };
    }

    [Fact]
    public async Task Handle_ValidPdf_ReturnsUploadedResponse()
    {
        // Arrange
        _bookRepoMock
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Book>());

        _fileStorageMock
            .Setup(s => s.UploadFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("books/2026/02/abc_the-alchemist.pdf");

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var command = CreateCommand();

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().NotBeEmpty();
        result.Status.Should().Be("Uploaded");
        result.Message.Should().Be("Book uploaded successfully");
    }

    [Fact]
    public async Task Handle_ValidEpub_ReturnsUploadedResponse()
    {
        _bookRepoMock
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Book>());

        _fileStorageMock
            .Setup(s => s.UploadFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("books/2026/02/abc_novel.epub");

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var command = CreateCommand(fileName: "novel.epub", contentType: "application/epub+zip");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Status.Should().Be("Uploaded");
    }

    [Fact]
    public async Task Handle_DuplicateBook_ThrowsInvalidOperationException()
    {
        var existingBook = new Book { Title = "Existing Book", ContentHash = "somehash" };
        _bookRepoMock
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Book> { existingBook });

        var command = CreateCommand();

        await _handler.Invoking(h => h.Handle(command, CancellationToken.None))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task Handle_DbSaveFails_RollsBackUploadedFile()
    {
        _bookRepoMock
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Book>());

        const string storagePath = "books/2026/02/abc_the-alchemist.pdf";
        _fileStorageMock
            .Setup(s => s.UploadFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(storagePath);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("DB connection failed"));

        var command = CreateCommand();

        // Act & Assert
        await _handler.Invoking(h => h.Handle(command, CancellationToken.None))
            .Should().ThrowAsync<Exception>()
            .WithMessage("DB connection failed");

        // Verify rollback: file should be deleted
        _fileStorageMock.Verify(
            s => s.DeleteFileAsync(storagePath, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_SavesBookWithCorrectFileType()
    {
        _bookRepoMock
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Book>());

        _fileStorageMock
            .Setup(s => s.UploadFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("books/2026/02/abc_book.pdf");

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        Book? capturedBook = null;
        _bookRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .Callback<Book, CancellationToken>((book, _) => capturedBook = book)
            .ReturnsAsync((Book b, CancellationToken _) => b);

        var command = CreateCommand();
        await _handler.Handle(command, CancellationToken.None);

        capturedBook.Should().NotBeNull();
        capturedBook!.FileType.Should().Be("pdf");
        capturedBook.ProcessingStatus.Should().Be(BookProcessingStatus.Uploaded);
        capturedBook.OriginalFileName.Should().Be("the-alchemist.pdf");
    }

    [Fact]
    public async Task Handle_SavesMetadataNotFileContent()
    {
        _bookRepoMock
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Book, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Book>());

        _fileStorageMock
            .Setup(s => s.UploadFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("books/2026/02/abc_book.pdf");

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        Book? capturedBook = null;
        _bookRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .Callback<Book, CancellationToken>((book, _) => capturedBook = book)
            .ReturnsAsync((Book b, CancellationToken _) => b);

        var command = CreateCommand();
        await _handler.Handle(command, CancellationToken.None);

        // Verify only metadata is saved — entity has storage path, not raw file bytes
        capturedBook.Should().NotBeNull();
        capturedBook!.BlobStoragePath.Should().NotBeNullOrEmpty();
        capturedBook.Title.Should().Be("The Alchemist");
        capturedBook.Author.Should().Be("Paulo Coelho");
        capturedBook.FileSizeBytes.Should().Be(5 * 1024 * 1024);

        // File storage service was called to save the actual file
        _fileStorageMock.Verify(
            s => s.UploadFileAsync(It.IsAny<Stream>(), "the-alchemist.pdf", "application/pdf", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
