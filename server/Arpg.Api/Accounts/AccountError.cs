namespace Arpg.Api.Accounts;

public enum AccountError
{
    InvalidName,
    InvalidPassword,
    NameTaken,
    WrongCredentials,
    TooManyAttempts
}

public static class AccountErrors
{
    public static IResult ToProblem(this AccountError error)
    {
        var (statusCode, message) = Describe(error);
        return Results.Problem(
            message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["code"] = error.ToString() });
    }

    private static (int StatusCode, string Message) Describe(AccountError error)
    {
        return error switch
        {
            AccountError.InvalidName =>
                (StatusCodes.Status400BadRequest, "O nome precisa ter de 3 a 20 letras sem acento, números ou _."),
            AccountError.InvalidPassword =>
                (StatusCodes.Status400BadRequest, "A senha precisa ter de 8 a 128 caracteres."),
            AccountError.NameTaken => (StatusCodes.Status409Conflict, "Já existe uma conta com esse nome."),
            AccountError.TooManyAttempts =>
                (StatusCodes.Status429TooManyRequests, "Muitas tentativas. Espere um minuto e tente de novo."),
            _ => (StatusCodes.Status401Unauthorized, "Conta ou senha incorreta.")
        };
    }
}
