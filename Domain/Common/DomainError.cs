using LanguageExt.Common;

namespace Domain.Common;

/// <summary>
/// Domain-level error. Derives from LanguageExt's <see cref="Expected"/> (an
/// <see cref="Error"/>) so domain factories/commands can return Either&lt;Error, T&gt;
/// directly and flow through the handler railway without any conversion.
/// </summary>
public record DomainError : Expected
{
    // 400 == a domain/validation error by default.
    public DomainError(string message, int code = 400) : base(message, code, default)
    {
    }

    public new static DomainError New(string message) => new(message);

    // A save that lost a race with another change to the same aggregate.
    public const int ConflictCode = 409;

    public static DomainError Conflict(string message) => new(message, ConflictCode);

    // The aggregate is held by someone else (a character playing in a session).
    public const int LockedCode = 423;

    public static DomainError Locked(string message) => new(message, LockedCode);

    // ---- The code the client has a phrase for, its args and the fields of the form it is about ----

    // null: a refusal nobody has given a code.
    public string? ErrorCode { get; private init; }
    public IReadOnlyDictionary<string, MessageArg>? Args { get; private init; }
    public IReadOnlyList<FieldError>? FieldErrors { get; init; }

    public static DomainError Of(string code, MessageText text, int status = 400) => Of(Common.Message.Of(code, text), status);

    public static DomainError Of(string code, string text, int status = 400) => Of(Common.Message.Of(code, text), status);

    public static DomainError Of(Message reason, int status = 400)
        => new(reason.Text, status) { ErrorCode = reason.Code, Args = reason.Args };

    public Message Reason => new(ErrorCode, Message, Args);

    // About this field: a path of the request's own names ("levelProgressions[2].name").
    public DomainError At(string field) => this with { FieldErrors = [new FieldError(field, ErrorCode, Args, Message)] };

    // The fields it is about are of a part of the request: "name" of "features[0]" is "features[0].name".
    public DomainError Under(string part)
        => FieldErrors is null ? At(part) : this with { FieldErrors = FieldErrors.Select(f => f with { Field = $"{part}.{f.Field}" }).ToList() };

    // The same refusal said of something by its name. The field keeps the reason alone: the form shows it at its place.
    public DomainError About(MessageArg subject)
        => Of("common.with-reason", $"{subject:subject}: {Reason:reason}", Code) with { FieldErrors = FieldErrors };
}

// What is wrong with one field of the request.
public sealed record FieldError(string Field, string? Code, IReadOnlyDictionary<string, MessageArg>? Args, string Text);
