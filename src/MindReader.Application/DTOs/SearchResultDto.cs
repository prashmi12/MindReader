namespace MindReader.Application.DTOs;

/// <summary>
/// Result of a semantic search across book chunks.
/// </summary>
public record SearchResultDto
{
    public Guid ChunkId { get; init; }
    public Guid BookId { get; init; }
    public string BookTitle { get; init; } = string.Empty;
    public string BookAuthor { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public double Score { get; init; }
    public int StartPage { get; init; }
    public int EndPage { get; init; }
    public string? ChapterTitle { get; init; }
}

public record SearchResponse
{
    public string Query { get; init; } = string.Empty;
    public int TotalResults { get; init; }
    public double SearchTimeMs { get; init; }
    public IReadOnlyList<SearchResultDto> Results { get; init; } = [];
}
