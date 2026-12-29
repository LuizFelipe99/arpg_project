namespace ArpgBase.Core;

public interface ILoadingScene
{
    event Action<string, float>? LoadingAdvanced;

    Task Loading { get; }
}
