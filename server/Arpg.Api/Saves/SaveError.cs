namespace Arpg.Api.Saves;

public enum SaveError
{
    InvalidSave,
    TooManyCharacters,
    SaveConflict,
    ImpossibleSave
}

public static class SaveErrors
{
    public static IResult ToProblem(this SaveError error)
    {
        var (statusCode, message) = Describe(error);
        return Results.Problem(
            message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["code"] = error.ToString() });
    }

    private static (int StatusCode, string Message) Describe(SaveError error)
    {
        return error switch
        {
            SaveError.SaveConflict =>
                (StatusCodes.Status409Conflict, "Esta conta foi salva por outro jogo aberto."),
            SaveError.TooManyCharacters =>
                (StatusCodes.Status400BadRequest, $"A conta pode ter até {CharacterDocumentReader.MaximumCharacterCount} personagens."),
            SaveError.ImpossibleSave =>
                (StatusCodes.Status422UnprocessableEntity,
                    "O servidor recusou o último save. Entre de novo para voltar ao anterior."),
            _ => (StatusCodes.Status400BadRequest, "O servidor não reconheceu o save enviado.")
        };
    }
}

public sealed record SaveResult(SaveReceipt? Receipt, SaveError? Error)
{
    public static SaveResult Succeed(long revision) => new(new SaveReceipt(revision), null);

    public static SaveResult Fail(SaveError error) => new(null, error);
}
