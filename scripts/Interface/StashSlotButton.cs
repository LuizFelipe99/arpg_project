using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class StashSlotButton : ItemSlotButton
{
    private static readonly Vector2 PreviewSize = new(40f, 40f);

    private bool _isDragging;

    public event Action<ItemInstance, bool>? WithdrawRequested;
    public event Action<StashDragPayload, int>? PayloadDropped;

    public int SlotPosition { get; private set; }
    public int TabIndex { get; set; }

    public void InitializeSlot(Vector2 size, int slotPosition)
    {
        Initialize(size);
        SlotPosition = slotPosition;
        if (!MobilePlatform.IsActive)
        {
            GuiInput += HandleRelease;
        }
    }

    public override void Activate()
    {
        if (Item is not null)
        {
            WithdrawRequested?.Invoke(Item, false);
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (MobilePlatform.IsActive || Item is null || ItemIcon is null)
        {
            return default;
        }

        _isDragging = true;
        SetDragPreview(new TextureRect
        {
            Texture = ItemIcon,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Size = PreviewSize,
            Position = -PreviewSize / 2f,
            Modulate = new Color(1f, 1f, 1f, 0.85f)
        });
        return StashDragPayload.Create(Item, new StashLocation(TabIndex, SlotPosition));
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        return StashDragPayload.Read(data) is not null;
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (StashDragPayload.Read(data) is not { } payload)
        {
            return;
        }

        PayloadDropped?.Invoke(payload, SlotPosition);
    }

    private void HandleRelease(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Left } mouseButton)
        {
            return;
        }

        if (mouseButton.Pressed)
        {
            _isDragging = false;
            return;
        }

        if (_isDragging || Item is null)
        {
            return;
        }

        if (!new Rect2(Vector2.Zero, Size).HasPoint(mouseButton.Position))
        {
            return;
        }

        WithdrawRequested?.Invoke(Item, mouseButton.CtrlPressed);
    }
}
