namespace ArpgBase.Accounts;

public enum ApiFailureKind
{
    Unreachable,
    SignedOut,
    Rejected
}

public sealed record ApiFailure(ApiFailureKind Kind, string Message, int WaitSeconds = 0);

public sealed record ApiResult<TContent>(TContent? Content, ApiFailure? Failure)
    where TContent : class
{
    public static ApiResult<TContent> Succeed(TContent content) => new(content, null);

    public static ApiResult<TContent> Fail(ApiFailure failure) => new(null, failure);
}
