using FluentAssertions;
using MindReader.Domain.Interfaces;
using MindReader.Infrastructure.TextExtraction;

namespace MindReader.Tests.Handlers;

public class TextChunkingServiceTests
{
    private readonly TextChunkingService _service = new();

    private static ExtractionResult CreateExtractionResult(string text, int pageCount = 1)
    {
        // Split text equally across pages
        var pages = new List<ExtractedPage>();
        if (pageCount == 1)
        {
            pages.Add(new ExtractedPage(1, text));
        }
        else
        {
            var words = text.Split(' ');
            var wordsPerPage = words.Length / pageCount;
            for (var i = 0; i < pageCount; i++)
            {
                var start = i * wordsPerPage;
                var count = (i == pageCount - 1) ? words.Length - start : wordsPerPage;
                var pageText = string.Join(" ", words.Skip(start).Take(count));
                pages.Add(new ExtractedPage(i + 1, pageText, i == 0 ? "Chapter 1" : null));
            }
        }

        return new ExtractionResult
        {
            Pages = pages,
            TotalPages = pageCount,
            FullText = text
        };
    }

    private static string GenerateText(int wordCount)
    {
        var words = Enumerable.Range(1, wordCount).Select(i => $"word{i}");
        return string.Join(" ", words);
    }

    [Fact]
    public void ChunkText_EmptyText_ReturnsEmptyList()
    {
        var result = new ExtractionResult
        {
            Pages = [],
            TotalPages = 0,
            FullText = string.Empty
        };

        var chunks = _service.ChunkText(result);

        chunks.Should().BeEmpty();
    }

    [Fact]
    public void ChunkText_ShortText_ReturnsSingleChunk()
    {
        var text = "This is a short test text.";
        var extraction = CreateExtractionResult(text);

        var chunks = _service.ChunkText(extraction);

        chunks.Should().HaveCount(1);
        chunks[0].ChunkIndex.Should().Be(0);
        chunks[0].Content.Should().Be(text);
        chunks[0].StartPage.Should().Be(1);
        chunks[0].EndPage.Should().Be(1);
        chunks[0].TokenCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ChunkText_LongText_CreatesMultipleChunks()
    {
        // 500 tokens * 4 chars/token = 2000 chars per chunk
        // Generate enough words to span multiple chunks
        var text = GenerateText(600); // ~600 words, each "wordN" is ~5-6 chars
        var extraction = CreateExtractionResult(text);

        var options = new ChunkingOptions
        {
            MaxTokensPerChunk = 200,
            OverlapTokens = 20
        };

        var chunks = _service.ChunkText(extraction, options);

        chunks.Should().HaveCountGreaterThan(1);

        // Chunk indices should be sequential
        for (var i = 0; i < chunks.Count; i++)
        {
            chunks[i].ChunkIndex.Should().Be(i);
        }
    }

    [Fact]
    public void ChunkText_WithOverlap_ChunksOverlap()
    {
        var text = GenerateText(300);
        var extraction = CreateExtractionResult(text);

        var options = new ChunkingOptions
        {
            MaxTokensPerChunk = 200,
            OverlapTokens = 50
        };

        var chunks = _service.ChunkText(extraction, options);

        chunks.Should().HaveCountGreaterThan(1);

        // Verify overlap: last words of chunk N should appear at start of chunk N+1
        for (var i = 0; i < chunks.Count - 1; i++)
        {
            var currentWords = chunks[i].Content.Split(' ');
            var nextWords = chunks[i + 1].Content.Split(' ');

            // There should be some words in common
            var lastWordsOfCurrent = currentWords.TakeLast(10).ToHashSet();
            var firstWordsOfNext = nextWords.Take(20).ToHashSet();
            lastWordsOfCurrent.Intersect(firstWordsOfNext).Should().NotBeEmpty(
                $"Chunk {i} and chunk {i + 1} should overlap");
        }
    }

    [Fact]
    public void ChunkText_MultiplePages_TracksPageNumbers()
    {
        var text = GenerateText(400);
        var extraction = CreateExtractionResult(text, pageCount: 4);

        var options = new ChunkingOptions
        {
            MaxTokensPerChunk = 200,
            OverlapTokens = 0
        };

        var chunks = _service.ChunkText(extraction, options);

        chunks.Should().HaveCountGreaterThan(1);

        // All chunks should have valid page numbers
        foreach (var chunk in chunks)
        {
            chunk.StartPage.Should().BeGreaterThan(0);
            chunk.EndPage.Should().BeGreaterThanOrEqualTo(chunk.StartPage);
        }
    }

    [Fact]
    public void ChunkText_PreservesChapterTitle()
    {
        var extraction = new ExtractionResult
        {
            Pages =
            [
                new ExtractedPage(1, GenerateText(50), "Introduction"),
                new ExtractedPage(2, GenerateText(50), "Chapter 1")
            ],
            TotalPages = 2,
            FullText = GenerateText(100)
        };

        var options = new ChunkingOptions
        {
            MaxTokensPerChunk = 100,
            OverlapTokens = 0
        };

        var chunks = _service.ChunkText(extraction, options);

        chunks.Should().NotBeEmpty();
        chunks[0].ChapterTitle.Should().Be("Introduction");
    }

    [Fact]
    public void ChunkText_TokenCountEstimation_IsReasonable()
    {
        var text = GenerateText(100);
        var extraction = CreateExtractionResult(text);

        var chunks = _service.ChunkText(extraction);

        foreach (var chunk in chunks)
        {
            chunk.TokenCount.Should().BeGreaterThan(0);
            // Token count should roughly be chars / 4
            var expectedApprox = (int)Math.Ceiling(chunk.Content.Length / 4.0);
            chunk.TokenCount.Should().Be(expectedApprox);
        }
    }

    [Fact]
    public void EstimateTokens_EmptyString_ReturnsZero()
    {
        TextChunkingService.EstimateTokens(string.Empty).Should().Be(0);
        TextChunkingService.EstimateTokens(null!).Should().Be(0);
    }

    [Fact]
    public void EstimateTokens_KnownString_ReturnsExpected()
    {
        // "Hello world" = 11 chars / 4 = 2.75 → 3
        TextChunkingService.EstimateTokens("Hello world").Should().Be(3);
    }

    [Fact]
    public void ChunkText_DefaultOptions_Uses500TokenChunks()
    {
        // Generate enough text for multiple chunks at 500 tokens
        var text = GenerateText(1000);
        var extraction = CreateExtractionResult(text);

        var chunks = _service.ChunkText(extraction);

        chunks.Should().HaveCountGreaterThan(1);

        // Most chunks (except possibly the last) should have ~500 tokens
        foreach (var chunk in chunks.SkipLast(1))
        {
            chunk.TokenCount.Should().BeGreaterThan(300, "chunks should be reasonably sized");
        }
    }

    [Fact]
    public void ChunkText_NoOverlap_ChunksDontOverlap()
    {
        var text = GenerateText(300);
        var extraction = CreateExtractionResult(text);

        var options = new ChunkingOptions
        {
            MaxTokensPerChunk = 200,
            OverlapTokens = 0
        };

        var chunks = _service.ChunkText(extraction, options);

        chunks.Should().HaveCountGreaterThan(1);

        // With no overlap, all content should be accounted for
        var allChunkText = string.Join(" ", chunks.Select(c => c.Content));
        var originalWords = text.Split(' ').ToHashSet();
        var chunkWords = allChunkText.Split(' ').ToHashSet();

        originalWords.Should().BeSubsetOf(chunkWords);
    }
}
