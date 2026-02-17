namespace MindReader.Domain.Entities;

/// <summary>
/// Stores conversation history for the chat-with-books feature.
/// </summary>
public class ChatConversation : BaseEntity
{
    public string Title { get; set; } = "New Conversation";
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

public class ChatMessage : BaseEntity
{
    public Guid ConversationId { get; set; }
    public ChatRole Role { get; set; }
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// JSON array of source references (book ID, chunk ID, page) used to generate this response.
    /// </summary>
    public string? SourceReferencesJson { get; set; }

    public int? TokensUsed { get; set; }

    public ChatConversation Conversation { get; set; } = null!;
}

public enum ChatRole
{
    User = 0,
    Assistant = 1,
    System = 2
}
