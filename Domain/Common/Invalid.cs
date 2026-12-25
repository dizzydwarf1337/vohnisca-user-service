namespace Domain.Common;

// What is wrong with a value of a form, said the same way everywhere. The code doesn't name the field, so there is always one.
public static class Invalid
{
    public static DomainError Required(string field, string text) => DomainError.Of("validation.required", text).At(field);

    public static DomainError TooLong(string field, int max, string text)
        => DomainError.Of(new Message("validation.too-long", text, new Dictionary<string, MessageArg> { ["max"] = max })).At(field);

    // A bound that isn't there is left out.
    public static DomainError OutOfRange(string field, string text, int? min = null, int? max = null)
    {
        var args = new Dictionary<string, MessageArg>();
        if (min is { } least) args["min"] = least;
        if (max is { } most) args["max"] = most;
        return DomainError.Of(new Message("validation.out-of-range", text, args)).At(field);
    }
}
