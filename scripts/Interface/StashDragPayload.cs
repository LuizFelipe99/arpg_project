using ArpgBase.Items;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class StashDragPayload : RefCounted
{
    public ItemInstance Item { get; private set; } = null!;
    public StashLocation Source { get; private set; }

    public static StashDragPayload Create(ItemInstance item, StashLocation source)
    {
        return new StashDragPayload { Item = item, Source = source };
    }

    public static StashDragPayload? Read(Variant data)
    {
        return data.VariantType == Variant.Type.Object ? data.AsGodotObject() as StashDragPayload : null;
    }
}
