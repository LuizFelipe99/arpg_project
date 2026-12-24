namespace ArpgBase.Core;

public static class GameLog
{
    public static void Warn(string message) => Console.Error.WriteLine($"Aviso: {message}");

    public static void ReportError(string message) => Console.Error.WriteLine($"Erro: {message}");
}
