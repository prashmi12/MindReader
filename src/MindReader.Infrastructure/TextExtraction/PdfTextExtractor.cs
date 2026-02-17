using Microsoft.Extensions.Logging;
using MindReader.Domain.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace MindReader.Infrastructure.TextExtraction;

/// <summary>
/// Extracts text from PDF files using PdfPig.
/// </summary>
public class PdfTextExtractor : ITextExtractionService
{
    private readonly ILogger<PdfTextExtractor> _logger;

    public PdfTextExtractor(ILogger<PdfTextExtractor> logger)
    {
        _logger = logger;
    }

    public string SupportedFileType => "pdf";

    public Task<ExtractionResult> ExtractTextAsync(Stream fileStream, CancellationToken ct = default)
    {
        var pages = new List<ExtractedPage>();

        using var document = PdfDocument.Open(fileStream);
        _logger.LogInformation("Extracting text from PDF with {PageCount} pages", document.NumberOfPages);

        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();

            var rawText = page.Text;
            var cleanedText = CleanText(rawText);

            if (!string.IsNullOrWhiteSpace(cleanedText))
            {
                pages.Add(new ExtractedPage(page.Number, cleanedText));
            }
        }

        var fullText = string.Join("\n\n", pages.Select(p => p.Text));

        _logger.LogInformation(
            "PDF extraction complete: {PageCount} pages, {CharCount} characters",
            pages.Count, fullText.Length);

        return Task.FromResult(new ExtractionResult
        {
            Pages = pages,
            TotalPages = document.NumberOfPages,
            FullText = fullText
        });
    }

    /// <summary>
    /// Clean extracted text: normalize whitespace, remove control characters, etc.
    /// </summary>
    private static string CleanText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        // Remove null bytes and control characters (keep \n, \r, \t)
        var cleaned = new string(text
            .Where(c => !char.IsControl(c) || c == '\n' || c == '\r' || c == '\t')
            .ToArray());

        // Normalize line endings
        cleaned = cleaned.Replace("\r\n", "\n").Replace("\r", "\n");

        // Collapse multiple blank lines into one
        while (cleaned.Contains("\n\n\n"))
            cleaned = cleaned.Replace("\n\n\n", "\n\n");

        // Collapse multiple spaces into single space (but preserve newlines)
        var lines = cleaned.Split('\n')
            .Select(line => CollapseSpaces(line.Trim()))
            .ToArray();

        cleaned = string.Join("\n", lines);

        return cleaned.Trim();
    }

    private static string CollapseSpaces(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var result = new char[text.Length];
        var resultIndex = 0;
        var lastWasSpace = false;

        foreach (var c in text)
        {
            if (c == ' ' || c == '\t')
            {
                if (!lastWasSpace)
                {
                    result[resultIndex++] = ' ';
                    lastWasSpace = true;
                }
            }
            else
            {
                result[resultIndex++] = c;
                lastWasSpace = false;
            }
        }

        return new string(result, 0, resultIndex);
    }
}
