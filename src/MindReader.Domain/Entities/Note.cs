namespace MindReader.Domain.Entities;

public class Note : BaseEntity
{
    public Guid BookId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int? Page { get; set; }
    public string? ChapterReference { get; set; }

    public Book Book { get; set; } = null!;
}
