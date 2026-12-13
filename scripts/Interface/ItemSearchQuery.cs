namespace ArpgBase.Interface;

public sealed class ItemSearchQuery
{
    public event Action? Changed;

    public string Text { get; private set; } = string.Empty;
    public bool IsActive => Text.Trim().Length > 0;

    public void Change(string text)
    {
        if (text == Text)
        {
            return;
        }

        Text = text;
        Changed?.Invoke();
    }
}
