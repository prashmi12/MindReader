namespace MindReader.Domain.Interfaces;

/// <summary>
/// Represents a chunk of text produced by the chunking service.
/// </summary>
public record TextChunk
{
    public int ChunkIndex { get; init; }
    public string Content { get; init; } = string.Empty;
    public int StartPage { get; init; }
    public int EndPage { get; init; }
    public int TokenCount { get; init; }
    public string? ChapterTitle { get; init; }
}

/// <summary>
/// Options for controlling text chunking behavior.
/// </summary>
public record ChunkingOptions
{
    /// <summary>Target number of tokens per chunk (default: 500).</summary>
    public int MaxTokensPerChunk { get; init; } = 500;

    /// <summary>Number of overlapping tokens between consecutive chunks (default: 50).</summary>
    public int OverlapTokens { get; init; } = 50;
}

/// <summary>
/// Breaks extracted text into overlapping chunks suitable for embedding.
/// </summary>
public interface ITextChunkingService
{
    /// <summary>
    /// Split extracted pages into overlapping chunks.
    /// </summary>
    IReadOnlyList<TextChunk> ChunkText(ExtractionResult extractionResult, ChunkingOptions? options = null);
}
