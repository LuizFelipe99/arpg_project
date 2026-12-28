namespace ArpgBase.Mobile;

public static class TouchInspection
{
    private static object? _inspectedSubject;

    public static bool IsInspecting(object subject) => subject.Equals(_inspectedSubject);

    public static bool Confirms(object subject)
    {
        if (!MobilePlatform.IsActive || IsInspecting(subject))
        {
            return true;
        }

        _inspectedSubject = subject;
        return false;
    }

    public static void Clear() => _inspectedSubject = null;
}
