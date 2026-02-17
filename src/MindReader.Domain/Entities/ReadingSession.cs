namespace MindReader.Domain.Entities;

public class ReadingSession : BaseEntity
{
    public Guid BookId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int StartPage { get; set; }
    public int EndPage { get; set; }
    public int PagesRead => EndPage - StartPage;

    // Navigation
    public Book Book { get; set; } = null!;
}
