namespace Arpg.Api.Saves;

public sealed class GroundItem
{
    public required Guid Id { get; init; }
    public required string Content { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
