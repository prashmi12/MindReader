namespace MindReader.Domain.Entities;

/// <summary>
/// Tracks AI-discovered reading patterns and insights.
/// </summary>
public class ReadingInsight : BaseEntity
{
    public InsightType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// JSON payload with structured insight data (themes, stats, trends).
    /// </summary>
    public string DataJson { get; set; } = "{}";

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public bool IsDismissed { get; set; }
}

public enum InsightType
{
    ThemePattern = 0,
    ReadingTrend = 1,
    MoodShift = 2,
    GenreDistribution = 3,
    AuthorPattern = 4,
    CrossBookConnection = 5,
    Recommendation = 6
}
