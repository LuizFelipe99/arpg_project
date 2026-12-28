using ArpgBase.Items;

namespace ArpgBase.Interface;

public enum ChatScope
{
    Local,
    Global,
    Trade,
    Notice
}

public sealed record ChatEntry(ChatScope Scope, string Sender, string Text, ItemInstance? Item = null)
{
    public bool IsAnnouncement => Sender.Length == 0;

    public bool IsVisibleIn(ChatScope? scope) => scope is null || Scope == ChatScope.Notice || Scope == scope;
}
