namespace MindReader.Domain.Interfaces;

/// <summary>
/// Abstraction for vector search across book chunks.
/// </summary>
public interface IVectorSearchService
{
    Task IndexChunkAsync(Guid chunkId, string content, float[] embedding, IDictionary<string, string> metadata, CancellationToken ct = default);
    Task IndexChunksAsync(IEnumerable<VectorDocument> documents, CancellationToken ct = default);
    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(float[] queryEmbedding, int topK = 5, string? filter = null, CancellationToken ct = default);
    Task DeleteByBookIdAsync(Guid bookId, CancellationToken ct = default);
}

public record VectorDocument(
    Guid Id,
    Guid BookId,
    string Content,
    float[] Embedding,
    int ChunkIndex,
    int StartPage,
    int EndPage,
    string? ChapterTitle
);

public record VectorSearchResult(
    Guid ChunkId,
    Guid BookId,
    string Content,
    double Score,
    int StartPage,
    int EndPage,
    string? ChapterTitle
);
