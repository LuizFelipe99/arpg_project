namespace Arpg.Api.Chat;

public enum ChatError
{
    EmptyMessage,
    UnknownItem,
    TooManyMessages
}

public static class ChatErrors
{
    public static IResult ToProblem(this ChatError error, int waitSeconds = 0)
    {
        var (statusCode, message) = Describe(error);
        return Results.Problem(
            message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.ToString(),
                ["waitSeconds"] = waitSeconds
            });
    }

    private static (int StatusCode, string Message) Describe(ChatError error)
    {
        return error switch
        {
            ChatError.EmptyMessage => (StatusCodes.Status400BadRequest, "A mensagem está vazia."),
            ChatError.UnknownItem => (
                StatusCodes.Status409Conflict,
                "O servidor ainda não recebeu este item. Tente de novo em alguns segundos."),
            _ => (StatusCodes.Status429TooManyRequests, "Espere um pouco antes de mandar outra mensagem.")
        };
    }
}
