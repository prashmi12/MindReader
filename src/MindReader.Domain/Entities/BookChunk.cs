namespace MindReader.Domain.Entities;

/// <summary>
/// Represents a chunk of text from a book, used for embedding and vector search.
/// Books are split into overlapping chunks for better retrieval.
/// </summary>
public class BookChunk : BaseEntity
{
    public Guid BookId { get; set; }
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = string.Empty;
    public int StartPage { get; set; }
    public int EndPage { get; set; }
    public int TokenCount { get; set; }
    public string? ChapterTitle { get; set; }

    /// <summary>
    /// The embedding vector stored as a JSON array of floats.
    /// Used for basic SQL-based vector search in Phase 1.
    /// For production, use Azure AI Search.
    /// </summary>
    public string? EmbeddingJson { get; set; }

    /// <summary>
    /// Whether the embedding has been generated for this chunk.
    /// </summary>
    public bool IsEmbedded { get; set; }

    // Navigation
    public Book Book { get; set; } = null!;
}
