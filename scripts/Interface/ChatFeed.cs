using ArpgBase.Chat;
using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class ChatFeed : RichTextLabel
{
    private const int MaximumEntries = 100;

    private static readonly Color LocalColor = new(0.6f, 0.85f, 1f);
    private static readonly Color GlobalColor = new(1f, 0.82f, 0.45f);
    private static readonly Color TradeColor = new(0.56f, 0.93f, 0.6f);
    private static readonly Color NoticeColor = new(0.75f, 0.75f, 0.78f);

    private readonly List<ChatEntry> _entries = [];

    private GameCatalog _catalog = null!;
    private ChatScope? _visibleScope;

    public event Action<ItemInstance?>? ItemHovered;

    public void Initialize(GameCatalog catalog, int fontSize)
    {
        _catalog = catalog;
        ScrollFollowing = true;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        VerticalAlignment = VerticalAlignment.Bottom;
        AddThemeFontSizeOverride("normal_font_size", fontSize);
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", 4);
        MetaHoverStarted += meta => ItemHovered?.Invoke(_entries.ElementAtOrDefault(meta.AsInt32())?.Item);
        MetaHoverEnded += _ => ItemHovered?.Invoke(null);
    }

    public static Color GetColor(ChatScope scope)
    {
        return scope switch
        {
            ChatScope.Local => LocalColor,
            ChatScope.Global => GlobalColor,
            ChatScope.Trade => TradeColor,
            _ => NoticeColor
        };
    }

    public static string GetName(ChatScope scope)
    {
        return scope switch
        {
            ChatScope.Local => Localize("Local"),
            ChatScope.Trade => Localize("Trade"),
            _ => Localize("Global")
        };
    }

    public void Add(ChatEntry entry)
    {
        _entries.Add(entry);
        if (_entries.Count > MaximumEntries)
        {
            _entries.RemoveAt(0);
            Rebuild();
            return;
        }

        Write(_entries.Count - 1);
    }

    public void ShowOnly(ChatScope? scope)
    {
        if (_visibleScope == scope)
        {
            return;
        }

        _visibleScope = scope;
        Rebuild();
    }

    private void Rebuild()
    {
        ItemHovered?.Invoke(null);
        Clear();
        for (var entryIndex = 0; entryIndex < _entries.Count; entryIndex++)
        {
            Write(entryIndex);
        }
    }

    private void Write(int entryIndex)
    {
        var entry = _entries[entryIndex];
        if (!entry.IsVisibleIn(_visibleScope))
        {
            return;
        }

        if (GetTotalCharacterCount() > 0)
        {
            Newline();
        }

        if (entry.Scope == ChatScope.Notice)
        {
            WriteColored(entry.Text, NoticeColor);
            return;
        }

        var senderPrefix = entry.IsAnnouncement ? string.Empty : $"{entry.Sender}: ";
        WriteColored($"[{GetName(entry.Scope)}] {senderPrefix}", GetColor(entry.Scope));
        WriteMessage(entry, entryIndex);
    }

    private void WriteMessage(ChatEntry entry, int entryIndex)
    {
        var markIndex = entry.Text.IndexOf(ChatItemMark.Mark);
        if (entry.Item is not { } item || markIndex < 0)
        {
            WriteColored(entry.Text.Replace(ChatItemMark.Mark.ToString(), Localize("[item indisponível]")), Colors.White);
            return;
        }

        var textColor = entry.IsAnnouncement ? GetColor(entry.Scope) : Colors.White;
        WriteColored(entry.Text[..markIndex], textColor);
        PushMeta(entryIndex, MetaUnderline.OnHover);
        WriteColored(
            ChatItemMark.CreateLabel(_catalog.GetItem(item.DefinitionId).Name),
            Color.FromHtml(_catalog.GetRarity(item.RarityId).ColorHex));
        Pop();
        WriteColored(entry.Text[(markIndex + 1)..], textColor);
    }

    private void WriteColored(string text, Color color)
    {
        PushColor(color);
        AddText(text);
        Pop();
    }
}
