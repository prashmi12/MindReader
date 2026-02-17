namespace MindReader.Domain.Entities;

public class Highlight : BaseEntity
{
    public Guid BookId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Page { get; set; }
    public string? Color { get; set; } = "yellow";
    public string? UserNote { get; set; }

    public Book Book { get; set; } = null!;
}
