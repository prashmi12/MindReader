using MediatR;
using MindReader.Application.DTOs;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace MindReader.Application.Books.Commands.UploadBook;

public class UploadBookCommandHandler : IRequestHandler<UploadBookCommand, UploadBookResponse>
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<UploadBookCommandHandler> _logger;

    public UploadBookCommandHandler(
        IRepository<Book> bookRepository,
        IUnitOfWork unitOfWork,
        IFileStorageService fileStorage,
        ILogger<UploadBookCommandHandler> logger)
    {
        _bookRepository = bookRepository;
        _unitOfWork = unitOfWork;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<UploadBookResponse> Handle(UploadBookCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Uploading book: {Title} by {Author}", request.Title, request.Author);

        // 1. Extract file type from extension
        var fileType = Path.GetExtension(request.FileName)?.TrimStart('.').ToLowerInvariant() ?? string.Empty;

        // 2. Compute content hash to detect duplicates
        var contentHash = await ComputeHashAsync(request.FileStream, cancellationToken);
        request.FileStream.Position = 0; // Reset after hashing

        // 3. Check for duplicate
        var existingBooks = await _bookRepository.FindAsync(b => b.ContentHash == contentHash, cancellationToken);
        if (existingBooks.Count > 0)
        {
            _logger.LogWarning("Duplicate book detected: {Title} (hash: {Hash})", request.Title, contentHash);
            throw new InvalidOperationException($"A book with the same content already exists: '{existingBooks[0].Title}'");
        }

        // 4. Upload file to storage
        var storagePath = await _fileStorage.UploadFileAsync(
            request.FileStream,
            request.FileName,
            request.ContentType,
            cancellationToken);

        try
        {
            // 5. Create book entity
            var book = new Book
            {
                Title = request.Title,
                Author = request.Author,
                Description = request.Description,
                Genre = request.Genre,
                Language = request.Language ?? "en",
                FileSizeBytes = request.FileSizeBytes,
                OriginalFileName = request.FileName,
                FileType = fileType,
                BlobStoragePath = storagePath,
                ContentHash = contentHash,
                ProcessingStatus = BookProcessingStatus.Uploaded,
                UploadedAt = DateTime.UtcNow
            };

            // 6. Persist to database
            await _bookRepository.AddAsync(book, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Book uploaded successfully: {BookId} - {Title}", book.Id, book.Title);

            return new UploadBookResponse
            {
                Id = book.Id,
                Status = book.ProcessingStatus.ToString(),
                Message = "Book uploaded successfully"
            };
        }
        catch (Exception ex)
        {
            // Rollback: delete the uploaded file if DB save fails
            _logger.LogError(ex, "Failed to save book metadata. Rolling back file upload: {Path}", storagePath);
            await _fileStorage.DeleteFileAsync(storagePath, cancellationToken);
            throw;
        }
    }

    private static async Task<string> ComputeHashAsync(Stream stream, CancellationToken ct)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = await sha256.ComputeHashAsync(stream, ct);
        return Convert.ToHexStringLower(hashBytes);
    }
}
