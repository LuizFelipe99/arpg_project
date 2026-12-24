namespace ArpgBase.Actions;

public sealed class LocalActionRunner(ActionExecutor executor) : IActionRunner
{
    public bool IsBusy => false;

    public Task<ActionOutcome> RunAsync(GameAction action) => Task.FromResult(executor.Execute(action));

    public void Collect(LootSource source, Action<LootBundle> deliver)
    {
        deliver(executor.Execute(new CollectLoot([source])).Loot[0]);
    }
}
