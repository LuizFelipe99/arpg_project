using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public abstract partial class WorkbenchSection : VBoxContainer
{
    private const int SectionSeparation = 10;
    private static string BusyText => Localize("Espere a ação anterior terminar.");

    protected WorkbenchServices Services { get; private set; } = null!;
    protected bool IsWorking { get; private set; }

    public event Action? RefreshRequested;
    public event Action? ReservationsChanged;
    public event Action<ItemInstance>? ItemCrafted;

    public abstract string InventoryHint { get; }
    public virtual bool RefusesLockedItems => false;

    public abstract bool Reserves(ItemInstance item);

    public abstract void Receive(ItemInstance item);

    public abstract bool TryReceiveCurrency(string currencyId);

    public abstract void Refresh();

    public abstract void Reset();

    protected void Prepare(WorkbenchServices services)
    {
        Services = services;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", SectionSeparation);
    }

    protected void RequestRefresh() => RefreshRequested?.Invoke();

    protected void AnnounceReservations() => ReservationsChanged?.Invoke();

    protected void AnnounceCraftedItem(ItemInstance item) => ItemCrafted?.Invoke(item);

    protected async Task<ActionOutcome> RunAsync(GameAction action)
    {
        if (IsWorking || Services.Actions.IsBusy)
        {
            return ActionOutcome.Fail(BusyText);
        }

        IsWorking = true;
        RequestRefresh();
        try
        {
            return await Services.Actions.RunAsync(action);
        }
        finally
        {
            IsWorking = false;
            RequestRefresh();
        }
    }
}
