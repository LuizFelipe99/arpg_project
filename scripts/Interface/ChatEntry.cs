using ArpgBase.Items;

namespace ArpgBase.Interface;

public enum ChatScope
{
    Local,
    Global,
    Notice
}

public sealed record ChatEntry(ChatScope Scope, string Sender, string Text, ItemInstance? Item = null)
{
    public bool IsVisibleIn(ChatScope? scope) => scope is null || Scope == ChatScope.Notice || Scope == scope;
}
