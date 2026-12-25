using Domain.Common;
using LanguageExt.Common;

namespace Application.Core.Responses;

public class RpcResponse<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public int StatusCode { get; set; } = 500;

    // Beside Error, for the client's own words: the code, its args and the fields of the form that are wrong (DomainError).
    public string? ErrorCode { get; set; }
    public IReadOnlyDictionary<string, MessageArg>? Args { get; set; }
    public IReadOnlyList<FieldError>? FieldErrors { get; set; }

    public static RpcResponse<T> Success(T data) =>
        new()
        {
            IsSuccess = true,
            Data = data,
            StatusCode = 200,
        };

    public static RpcResponse<T> Failure(Error error)
    {
        var refusal = error as DomainError;
        return new()
        {
            IsSuccess = false,
            Error = error.Message,
            StatusCode = error.Code,
            // Everything a person can be refused for has a code: without one it is a failure of ours.
            ErrorCode = refusal?.ErrorCode ?? "common.unexpected",
            Args = refusal?.Args,
            FieldErrors = refusal?.FieldErrors,
        };
    }
}
