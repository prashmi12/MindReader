namespace MindReader.Domain.Entities;

public class Book : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? Genre { get; set; }
    public string? Language { get; set; } = "en";
    public int TotalPages { get; set; }
    public long FileSizeBytes { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty; // "pdf" or "epub"
    public string BlobStoragePath { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public BookProcessingStatus ProcessingStatus { get; set; } = BookProcessingStatus.Uploaded;
    public string? ProcessingError { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public DateTime? UploadedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<BookChunk> Chunks { get; set; } = new List<BookChunk>();
    public ICollection<ReadingSession> ReadingSessions { get; set; } = new List<ReadingSession>();
    public ICollection<BookTag> BookTags { get; set; } = new List<BookTag>();
    public ICollection<Highlight> Highlights { get; set; } = new List<Highlight>();
    public ICollection<Note> Notes { get; set; } = new List<Note>();
}

public enum BookProcessingStatus
{
    Uploaded = 0,
    Extracting = 1,
    Chunking = 2,
    Embedding = 3,
    Indexing = 4,
    Completed = 5,
    Failed = 6
}
