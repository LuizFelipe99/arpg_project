namespace ArpgBase.Interface;

public sealed record CursorDefinition(
    string Id,
    string Name,
    string? TexturePath = null,
    string? BrightTexturePath = null,
    string? PressedTexturePath = null,
    string? ClickColorHex = null);
