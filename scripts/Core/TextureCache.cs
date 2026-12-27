using Godot;

namespace ArpgBase.Core;

public static class TextureCache
{
    private static Dictionary<string, Texture2D> _currentTextures = [];
    private static Dictionary<string, Texture2D> _previousTextures = [];

    public static Texture2D Load(string path)
    {
        if (_currentTextures.TryGetValue(path, out var knownTexture))
        {
            return knownTexture;
        }

        return _currentTextures[path] = _previousTextures.GetValueOrDefault(path) ?? GD.Load<Texture2D>(path);
    }

    public static void ForgetUnused()
    {
        (_previousTextures, _currentTextures) = (_currentTextures, _previousTextures);
        _currentTextures.Clear();
    }
}
