namespace ArpgLauncher.Tests;

public static class SampleContent
{
    public static byte[] Create(int size, uint seed)
    {
        var state = seed;
        var content = new byte[size];
        for (var index = 0; index < size; index++)
        {
            state = unchecked((state * 1664525) + 1013904223);
            content[index] = (byte)(state >> 24);
        }

        return content;
    }
}
