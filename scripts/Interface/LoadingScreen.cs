using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class LoadingScreen : CanvasLayer
{
    private const string ThemePath = "res://assets/ui/theme.tres";
    private const int CoverLayer = 100;
    private const int SettlingFrames = 3;
    private const float FileShare = 0.35f;
    private const float StatusBottomMargin = 46f;
    private const double FadeSeconds = 0.3d;

    private static LoadingScreen? _current;

    private readonly Label _statusLabel = new();
    private readonly PortalRing _ring = new() { Progress = 0f };
    private readonly PortalBackdrop _backdrop = new();
    private string _scenePath = string.Empty;

    public static void Open(SceneTree tree, string scenePath)
    {
        RemoveCurrentScene(tree);
        if (_current is { } loadingScreen)
        {
            loadingScreen._scenePath = scenePath;
            return;
        }

        _current = new LoadingScreen { _scenePath = scenePath, Layer = CoverLayer };
        tree.Root.AddChild(_current);
    }

    public override void _Ready()
    {
        _backdrop.Theme = GD.Load<Theme>(ThemePath);
        AddChild(_backdrop);
        _backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _backdrop.MouseFilter = Control.MouseFilterEnum.Stop;
        _backdrop.AddChild(_ring);
        _ring.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddStatusLabel();
        LoadRequestedScenes();
    }

    public override void _ExitTree()
    {
        if (_current == this)
        {
            _current = null;
        }
    }

    private static void RemoveCurrentScene(SceneTree tree)
    {
        if (tree.CurrentScene is not { } currentScene)
        {
            return;
        }

        tree.Root.RemoveChild(currentScene);
        currentScene.QueueFree();
    }

    private void AddStatusLabel()
    {
        _statusLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _statusLabel.AddThemeFontSizeOverride("font_size", 18);
        _statusLabel.AddThemeColorOverride("font_color", InterfacePalette.Frost);
        _statusLabel.AddThemeColorOverride("font_shadow_color", Colors.Black);
        _statusLabel.AddThemeConstantOverride("shadow_outline_size", 6);
        _backdrop.AddChild(_statusLabel);
        _statusLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        _statusLabel.GrowVertical = Control.GrowDirection.Begin;
        _statusLabel.OffsetTop = -StatusBottomMargin;
        _statusLabel.OffsetBottom = -StatusBottomMargin;
        ShowProgress(Localize("Abrindo o portal..."), 0f);
    }

    private async void LoadRequestedScenes()
    {
        string openedPath;
        do
        {
            openedPath = _scenePath;
            await OpenSceneAsync(openedPath);
        }
        while (openedPath != _scenePath || GetTree().CurrentScene is null);

        await FadeOutAsync();
        QueueFree();
    }

    private async Task OpenSceneAsync(string scenePath)
    {
        await WaitFramesAsync(1);
        var packedScene = await LoadFileAsync(scenePath);
        if (scenePath != _scenePath)
        {
            return;
        }

        GetTree().ChangeSceneToPacked(packedScene);
        await ToSignal(GetTree(), SceneTree.SignalName.SceneChanged);
        if (GetTree().CurrentScene is ILoadingScene loadingScene)
        {
            loadingScene.LoadingAdvanced += ShowSceneProgress;
            await loadingScene.Loading;
        }

        _ring.Progress = 1f;
        await WaitFramesAsync(SettlingFrames);
    }

    private async Task<PackedScene> LoadFileAsync(string scenePath)
    {
        if (ResourceLoader.LoadThreadedRequest(scenePath) != Error.Ok)
        {
            return GD.Load<PackedScene>(scenePath);
        }

        var progress = new Godot.Collections.Array();
        while (ResourceLoader.LoadThreadedGetStatus(scenePath, progress) == ResourceLoader.ThreadLoadStatus.InProgress)
        {
            _ring.Progress = FileShare * progress[0].AsSingle();
            await WaitFramesAsync(1);
        }

        return (PackedScene)ResourceLoader.LoadThreadedGet(scenePath);
    }

    private void ShowSceneProgress(string status, float progress)
    {
        ShowProgress(status, Mathf.Lerp(FileShare, 1f, progress));
    }

    private void ShowProgress(string status, float progress)
    {
        _statusLabel.Text = status;
        _ring.Progress = progress;
    }

    private async Task WaitFramesAsync(int frameCount)
    {
        for (var frame = 0; frame < frameCount; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task FadeOutAsync()
    {
        _backdrop.MouseFilter = Control.MouseFilterEnum.Ignore;
        var fadeTween = CreateTween();
        fadeTween.TweenProperty(_backdrop, "modulate:a", 0f, FadeSeconds);
        await ToSignal(fadeTween, Tween.SignalName.Finished);
    }
}
