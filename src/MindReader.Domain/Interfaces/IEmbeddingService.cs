namespace MindReader.Domain.Interfaces;

/// <summary>
/// Abstraction for generating text embeddings via Azure OpenAI.
/// </summary>
public interface IEmbeddingService
{
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default);
    Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(IEnumerable<string> texts, CancellationToken ct = default);
    int MaxTokensPerChunk { get; }
}
