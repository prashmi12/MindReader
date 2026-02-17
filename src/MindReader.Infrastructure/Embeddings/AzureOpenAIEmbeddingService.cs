using System.ClientModel;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MindReader.Domain.Interfaces;
using OpenAI.Embeddings;

namespace MindReader.Infrastructure.Embeddings;

public class AzureOpenAIEmbeddingOptions
{
    public const string SectionName = "AzureOpenAI";
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string EmbeddingDeployment { get; set; } = "text-embedding-ada-002";
    public int MaxTokensPerChunk { get; set; } = 8191;
    public int BatchSize { get; set; } = 16;
}

/// <summary>
/// Generates text embeddings using Azure OpenAI Embedding API.
/// </summary>
public class AzureOpenAIEmbeddingService : IEmbeddingService
{
    private readonly EmbeddingClient _client;
    private readonly AzureOpenAIEmbeddingOptions _options;
    private readonly ILogger<AzureOpenAIEmbeddingService> _logger;

    public AzureOpenAIEmbeddingService(
        IOptions<AzureOpenAIEmbeddingOptions> options,
        ILogger<AzureOpenAIEmbeddingService> logger)
    {
        _options = options.Value;
        _logger = logger;

        var azureClient = new AzureOpenAIClient(
            new Uri(_options.Endpoint),
            new AzureKeyCredential(_options.ApiKey));

        _client = azureClient.GetEmbeddingClient(_options.EmbeddingDeployment);
    }

    public int MaxTokensPerChunk => _options.MaxTokensPerChunk;

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text cannot be empty.", nameof(text));

        _logger.LogDebug("Generating embedding for text of length {Length}", text.Length);

        OpenAIEmbedding embedding = await _client.GenerateEmbeddingAsync(text, cancellationToken: ct);
        float[] vector = embedding.ToFloats().ToArray();

        _logger.LogDebug("Generated embedding with {Dimensions} dimensions", vector.Length);
        return vector;
    }

    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(
        IEnumerable<string> texts,
        CancellationToken ct = default)
    {
        var textList = texts.ToList();
        if (textList.Count == 0) return [];

        _logger.LogInformation("Generating embeddings for {Count} texts in batches of {BatchSize}",
            textList.Count, _options.BatchSize);

        var results = new List<float[]>(textList.Count);

        // Process in batches to avoid API limits
        for (int i = 0; i < textList.Count; i += _options.BatchSize)
        {
            var batch = textList.Skip(i).Take(_options.BatchSize).ToList();
            _logger.LogDebug("Processing embedding batch {BatchStart}-{BatchEnd} of {Total}",
                i + 1, Math.Min(i + _options.BatchSize, textList.Count), textList.Count);

            ClientResult<OpenAIEmbeddingCollection> response =
                await _client.GenerateEmbeddingsAsync(batch, cancellationToken: ct);

            foreach (var embedding in response.Value)
            {
                results.Add(embedding.ToFloats().ToArray());
            }
        }

        _logger.LogInformation("Generated {Count} embeddings successfully", results.Count);
        return results;
    }
}
