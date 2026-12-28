namespace Arpg.Api.Chat;

public sealed record ChatDraft(string? Text);

public sealed record ChatMessage(long Id, string Sender, string Text);

public sealed record ChatPage(IReadOnlyList<ChatMessage> Messages, long LastMessageId);
