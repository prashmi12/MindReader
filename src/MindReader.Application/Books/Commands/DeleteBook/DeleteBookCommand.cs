using MediatR;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MindReader.Application.Books.Commands.DeleteBook;

public record DeleteBookCommand(Guid Id) : IRequest<bool>;

public class DeleteBookCommandHandler : IRequestHandler<DeleteBookCommand, bool>
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<DeleteBookCommandHandler> _logger;

    public DeleteBookCommandHandler(
        IRepository<Book> bookRepository,
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage,
        ILogger<DeleteBookCommandHandler> logger)
    {
        _bookRepository = bookRepository;
        _unitOfWork = unitOfWork;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteBookCommand request, CancellationToken cancellationToken)
    {
        var book = await _bookRepository.GetByIdAsync(request.Id, cancellationToken);
        if (book is null) return false;

        // Delete file from storage
        await _fileStorage.DeleteFileAsync(book.BlobStoragePath, cancellationToken);

        // Delete from DB
        await _bookRepository.DeleteAsync(book, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Book deleted: {BookId} - {Title}", book.Id, book.Title);
        return true;
    }
}
