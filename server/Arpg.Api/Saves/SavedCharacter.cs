namespace Arpg.Api.Saves;

public sealed class SavedCharacter
{
    public required Guid AccountId { get; init; }
    public required Guid Id { get; init; }
    public required string Name { get; set; }
    public required string? ClassId { get; set; }
    public required int Level { get; set; }
    public required string Content { get; set; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}
