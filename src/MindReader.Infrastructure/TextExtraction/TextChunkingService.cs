using MindReader.Domain.Interfaces;

namespace MindReader.Infrastructure.TextExtraction;

/// <summary>
/// Splits extracted text into overlapping chunks suitable for embedding and retrieval.
/// Uses a simple word-boundary approach with token estimation (~4 chars ≈ 1 token for English text).
/// </summary>
public class TextChunkingService : ITextChunkingService
{
    private const double CharsPerToken = 4.0;

    public IReadOnlyList<TextChunk> ChunkText(ExtractionResult extractionResult, ChunkingOptions? options = null)
    {
        options ??= new ChunkingOptions();

        var maxCharsPerChunk = (int)(options.MaxTokensPerChunk * CharsPerToken);
        var overlapChars = (int)(options.OverlapTokens * CharsPerToken);

        // Build a flat list of (word, pageNumber, chapterTitle) to enable page-aware chunking
        var wordEntries = BuildWordEntries(extractionResult.Pages);

        if (wordEntries.Count == 0)
            return [];

        var chunks = new List<TextChunk>();
        var chunkIndex = 0;
        var wordIndex = 0;

        while (wordIndex < wordEntries.Count)
        {
            // Accumulate words until we hit the max chunk size
            var chunkWords = new List<WordEntry>();
            var charCount = 0;

            while (wordIndex < wordEntries.Count)
            {
                var entry = wordEntries[wordIndex];
                var wordLen = entry.Word.Length + 1; // +1 for space

                if (charCount + wordLen > maxCharsPerChunk && chunkWords.Count > 0)
                    break;

                chunkWords.Add(entry);
                charCount += wordLen;
                wordIndex++;
            }

            if (chunkWords.Count == 0)
                break;

            var content = string.Join(" ", chunkWords.Select(w => w.Word));
            var startPage = chunkWords.First().PageNumber;
            var endPage = chunkWords.Last().PageNumber;
            var chapterTitle = chunkWords.First().ChapterTitle;
            var tokenCount = EstimateTokens(content);

            chunks.Add(new TextChunk
            {
                ChunkIndex = chunkIndex++,
                Content = content,
                StartPage = startPage,
                EndPage = endPage,
                TokenCount = tokenCount,
                ChapterTitle = chapterTitle
            });

            // Move back by overlap amount for the next chunk
            if (wordIndex < wordEntries.Count && overlapChars > 0)
            {
                var overlapWordCount = CalculateOverlapWordCount(chunkWords, overlapChars);
                var chunkStartIndex = wordIndex - chunkWords.Count;
                wordIndex -= overlapWordCount;
                if (wordIndex < 0) wordIndex = 0;
                // Ensure we make forward progress
                if (wordIndex <= chunkStartIndex)
                    wordIndex = chunkStartIndex + chunkWords.Count;
            }
        }

        return chunks;
    }

    /// <summary>
    /// Build a flat list of word entries preserving page and chapter metadata.
    /// </summary>
    private static List<WordEntry> BuildWordEntries(IReadOnlyList<ExtractedPage> pages)
    {
        var entries = new List<WordEntry>();

        foreach (var page in pages)
        {
            var words = page.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
            {
                entries.Add(new WordEntry(word, page.PageNumber, page.ChapterTitle));
            }
        }

        return entries;
    }

    /// <summary>
    /// Calculate how many words from the end of the chunk correspond to the overlap character count.
    /// </summary>
    private static int CalculateOverlapWordCount(List<WordEntry> chunkWords, int overlapChars)
    {
        var charCount = 0;
        var wordCount = 0;

        for (var i = chunkWords.Count - 1; i >= 0; i--)
        {
            charCount += chunkWords[i].Word.Length + 1;
            wordCount++;

            if (charCount >= overlapChars)
                break;
        }

        return wordCount;
    }

    /// <summary>
    /// Estimate token count using character-based heuristic.
    /// ~4 characters ≈ 1 token for English text (GPT-style tokenization).
    /// </summary>
    public static int EstimateTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        return (int)Math.Ceiling(text.Length / CharsPerToken);
    }

    private record WordEntry(string Word, int PageNumber, string? ChapterTitle);
}
