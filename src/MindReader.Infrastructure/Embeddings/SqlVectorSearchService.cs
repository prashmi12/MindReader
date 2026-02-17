using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MindReader.Domain.Entities;
using MindReader.Domain.Interfaces;
using MindReader.Infrastructure.Data;

namespace MindReader.Infrastructure.Embeddings;

/// <summary>
/// SQL-based vector search using cosine similarity computed in-memory.
/// Loads embedded chunks from the database, deserializes their stored vectors,
/// and ranks them by cosine similarity to the query vector.
/// 
/// For production at scale, replace with Azure AI Search.
/// </summary>
public class SqlVectorSearchService : IVectorSearchService
{
    private readonly MindReaderDbContext _db;
    private readonly ILogger<SqlVectorSearchService> _logger;

    public SqlVectorSearchService(
        MindReaderDbContext db,
        ILogger<SqlVectorSearchService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task IndexChunkAsync(
        Guid chunkId,
        string content,
        float[] embedding,
        IDictionary<string, string> metadata,
        CancellationToken ct = default)
    {
        var chunk = await _db.BookChunks.FindAsync([chunkId], ct)
            ?? throw new InvalidOperationException($"Chunk not found: {chunkId}");

        chunk.EmbeddingJson = JsonSerializer.Serialize(embedding);
        chunk.IsEmbedded = true;

        await _db.SaveChangesAsync(ct);
        _logger.LogDebug("Indexed chunk {ChunkId}", chunkId);
    }

    public async Task IndexChunksAsync(
        IEnumerable<VectorDocument> documents,
        CancellationToken ct = default)
    {
        var docList = documents.ToList();
        _logger.LogInformation("Indexing {Count} chunks", docList.Count);

        // Load all relevant chunks in one query
        var chunkIds = docList.Select(d => d.Id).ToList();
        var chunks = await _db.BookChunks
            .Where(c => chunkIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);

        foreach (var doc in docList)
        {
            if (chunks.TryGetValue(doc.Id, out var chunk))
            {
                chunk.EmbeddingJson = JsonSerializer.Serialize(doc.Embedding);
                chunk.IsEmbedded = true;
            }
            else
            {
                _logger.LogWarning("Chunk {ChunkId} not found during indexing", doc.Id);
            }
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Indexed {Count} chunks successfully", docList.Count);
    }

    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        int topK = 5,
        string? filter = null,
        CancellationToken ct = default)
    {
        _logger.LogDebug("Searching for top {TopK} chunks", topK);

        // Build query — only chunks with embeddings
        IQueryable<BookChunk> query = _db.BookChunks
            .Where(c => c.IsEmbedded && c.EmbeddingJson != null);

        // Optional filter by bookId
        if (!string.IsNullOrEmpty(filter) && Guid.TryParse(filter, out var bookId))
        {
            query = query.Where(c => c.BookId == bookId);
        }

        // Load embedded chunks into memory for cosine similarity
        var embeddedChunks = await query
            .Select(c => new
            {
                c.Id,
                c.BookId,
                c.Content,
                c.EmbeddingJson,
                c.StartPage,
                c.EndPage,
                c.ChapterTitle
            })
            .AsNoTracking()
            .ToListAsync(ct);

        if (embeddedChunks.Count == 0)
        {
            _logger.LogWarning("No embedded chunks found for search");
            return [];
        }

        // Compute cosine similarity and rank
        var results = embeddedChunks
            .Select(c =>
            {
                var chunkEmbedding = JsonSerializer.Deserialize<float[]>(c.EmbeddingJson!);
                var score = CosineSimilarity(queryEmbedding, chunkEmbedding!);
                return new VectorSearchResult(
                    c.Id,
                    c.BookId,
                    c.Content,
                    score,
                    c.StartPage,
                    c.EndPage,
                    c.ChapterTitle);
            })
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .ToList();

        _logger.LogDebug("Search returned {Count} results (top score: {TopScore:F4})",
            results.Count, results.FirstOrDefault()?.Score ?? 0);

        return results;
    }

    public async Task DeleteByBookIdAsync(Guid bookId, CancellationToken ct = default)
    {
        // Clear embeddings for all chunks of this book
        var chunks = await _db.BookChunks
            .Where(c => c.BookId == bookId)
            .ToListAsync(ct);

        foreach (var chunk in chunks)
        {
            chunk.EmbeddingJson = null;
            chunk.IsEmbedded = false;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Cleared embeddings for book {BookId}", bookId);
    }

    /// <summary>
    /// Computes cosine similarity between two vectors.
    /// Returns value between -1 and 1, where 1 means identical direction.
    /// </summary>
    private static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            throw new ArgumentException($"Vector dimensions must match: {a.Length} vs {b.Length}");

        double dotProduct = 0;
        double normA = 0;
        double normB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * (double)b[i];
            normA += a[i] * (double)a[i];
            normB += b[i] * (double)b[i];
        }

        var denominator = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denominator == 0 ? 0 : dotProduct / denominator;
    }
}
