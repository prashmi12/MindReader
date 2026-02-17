using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using MindReader.Domain.Interfaces;
using VersOne.Epub;

namespace MindReader.Infrastructure.TextExtraction;

/// <summary>
/// Extracts text from EPUB files using VersOne.Epub.
/// </summary>
public partial class EpubTextExtractor : ITextExtractionService
{
    private readonly ILogger<EpubTextExtractor> _logger;

    public EpubTextExtractor(ILogger<EpubTextExtractor> logger)
    {
        _logger = logger;
    }

    public string SupportedFileType => "epub";

    public async Task<ExtractionResult> ExtractTextAsync(Stream fileStream, CancellationToken ct = default)
    {
        // VersOne.Epub requires a seekable stream; copy to MemoryStream if needed
        Stream readableStream = fileStream;
        if (!fileStream.CanSeek)
        {
            var ms = new MemoryStream();
            await fileStream.CopyToAsync(ms, ct);
            ms.Position = 0;
            readableStream = ms;
        }

        var book = await EpubReader.ReadBookAsync(readableStream);
        _logger.LogInformation("Extracting text from EPUB: {Title}", book.Title);

        var pages = new List<ExtractedPage>();
        var pageNumber = 1;

        // Extract text from reading order (the spine)
        var readingOrder = book.ReadingOrder;
        if (readingOrder is not null)
        {
            foreach (var contentFile in readingOrder)
            {
                ct.ThrowIfCancellationRequested();

                var htmlContent = contentFile.Content;
                if (string.IsNullOrWhiteSpace(htmlContent))
                    continue;

                var plainText = StripHtml(htmlContent);
                var cleanedText = CleanText(plainText);

                if (!string.IsNullOrWhiteSpace(cleanedText))
                {
                    // Try to extract chapter title from the HTML
                    var chapterTitle = ExtractChapterTitle(htmlContent);

                    pages.Add(new ExtractedPage(pageNumber, cleanedText, chapterTitle));
                    pageNumber++;
                }
            }
        }

        var fullText = string.Join("\n\n", pages.Select(p => p.Text));

        _logger.LogInformation(
            "EPUB extraction complete: {SectionCount} sections, {CharCount} characters",
            pages.Count, fullText.Length);

        return new ExtractionResult
        {
            Pages = pages,
            TotalPages = pages.Count,
            FullText = fullText
        };
    }

    /// <summary>
    /// Strip HTML tags and decode entities to get plain text.
    /// </summary>
    private static string StripHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        // Replace block-level elements with newlines
        var result = BlockTagRegex().Replace(html, "\n");

        // Remove all remaining HTML tags
        result = HtmlTagRegex().Replace(result, string.Empty);

        // Decode common HTML entities
        result = result
            .Replace("&amp;", "&")
            .Replace("&lt;", "<")
            .Replace("&gt;", ">")
            .Replace("&quot;", "\"")
            .Replace("&apos;", "'")
            .Replace("&#39;", "'")
            .Replace("&nbsp;", " ")
            .Replace("&#160;", " ");

        // Decode numeric entities
        result = NumericEntityRegex().Replace(result, m =>
        {
            if (int.TryParse(m.Groups[1].Value, out var code))
                return ((char)code).ToString();
            return m.Value;
        });

        return result;
    }

    /// <summary>
    /// Extract the first heading (h1-h3) as chapter title.
    /// </summary>
    private static string? ExtractChapterTitle(string html)
    {
        var match = HeadingRegex().Match(html);
        if (match.Success)
        {
            var title = HtmlTagRegex().Replace(match.Groups[1].Value, string.Empty).Trim();
            return string.IsNullOrWhiteSpace(title) ? null : title;
        }
        return null;
    }

    /// <summary>
    /// Clean extracted text: normalize whitespace, remove noise.
    /// </summary>
    private static string CleanText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        // Remove control characters (keep \n, \r, \t)
        var cleaned = new string(text
            .Where(c => !char.IsControl(c) || c == '\n' || c == '\r' || c == '\t')
            .ToArray());

        // Normalize line endings
        cleaned = cleaned.Replace("\r\n", "\n").Replace("\r", "\n");

        // Collapse multiple blank lines
        while (cleaned.Contains("\n\n\n"))
            cleaned = cleaned.Replace("\n\n\n", "\n\n");

        // Collapse spaces per line
        var lines = cleaned.Split('\n')
            .Select(line =>
            {
                var trimmed = line.Trim();
                return MultiSpaceRegex().Replace(trimmed, " ");
            })
            .ToArray();

        cleaned = string.Join("\n", lines);

        return cleaned.Trim();
    }

    [GeneratedRegex(@"</(p|div|br|h[1-6]|li|tr|blockquote|section|article)[\s>]", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTagRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"&#(\d+);")]
    private static partial Regex NumericEntityRegex();

    [GeneratedRegex(@"<h[1-3][^>]*>(.*?)</h[1-3]>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex MultiSpaceRegex();
}
