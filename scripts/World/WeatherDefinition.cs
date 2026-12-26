namespace ArpgBase.World;

public sealed record WeatherDefinition(
    string Id,
    int Count,
    float Width,
    float Height,
    float DriftX,
    float DriftY,
    float Sway,
    float Opacity,
    float Glimmer,
    IReadOnlyList<string> Colors,
    IReadOnlyList<string> ZoneIds);
