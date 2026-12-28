using System.Text.Json;

namespace Arpg.Api.Chat;

public sealed record ChatDraft(string? Text, Guid? CharacterId = null, Guid? ItemId = null, bool IsTrade = false);

public sealed record ChatMessage(
    long Id, string Sender, string Text, JsonElement? Item = null, bool IsDrop = false, bool IsTrade = false);

public sealed record ChatPage(IReadOnlyList<ChatMessage> Messages, long LastMessageId);
