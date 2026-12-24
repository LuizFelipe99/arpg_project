namespace ArpgBase.Actions;

public interface IActionRunner
{
    bool IsBusy { get; }

    Task<ActionOutcome> RunAsync(GameAction action);

    void Collect(LootSource source, Action<LootBundle> deliver);
}
