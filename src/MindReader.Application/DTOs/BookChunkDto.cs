using MindReader.Domain.Entities;

namespace MindReader.Application.DTOs;

public record BookChunkDto
{
    public Guid Id { get; init; }
    public Guid BookId { get; init; }
    public int ChunkIndex { get; init; }
    public string Content { get; init; } = string.Empty;
    public int StartPage { get; init; }
    public int EndPage { get; init; }
    public int TokenCount { get; init; }
    public string? ChapterTitle { get; init; }
    public bool IsEmbedded { get; init; }

    public static BookChunkDto FromEntity(BookChunk chunk) => new()
    {
        Id = chunk.Id,
        BookId = chunk.BookId,
        ChunkIndex = chunk.ChunkIndex,
        Content = chunk.Content,
        StartPage = chunk.StartPage,
        EndPage = chunk.EndPage,
        TokenCount = chunk.TokenCount,
        ChapterTitle = chunk.ChapterTitle,
        IsEmbedded = chunk.IsEmbedded
    };
}

public record BookChunksResponse
{
    public Guid BookId { get; init; }
    public IReadOnlyList<BookChunkDto> Chunks { get; init; } = [];
    public int TotalChunks { get; init; }
    public int TotalTokens { get; init; }
}
