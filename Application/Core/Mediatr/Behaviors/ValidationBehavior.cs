using System.Text.Json;
using Domain.Common;
using FluentValidation;
using FluentValidation.Results;
using LanguageExt.Common;
using MediatR;

namespace Application.Core.Mediatr.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken))
        );

        var errors = results
            .SelectMany(r => r.Errors)
            .Where(e => e != null)
            .ToList();

        if (errors.Count != 0)
        {
            Error error = DomainError.Of("validation.failed", string.Join("; ", errors.Select(e => e.ErrorMessage)), 422)
                with { FieldErrors = errors.SelectMany(Fields).ToList() };
            // Casting a boxed Error skips Either<Error, T>'s implicit conversion.
            var convert = typeof(TResponse).GetMethod("op_Implicit", [typeof(Error)])
                ?? throw new InvalidOperationException($"Cannot return a validation error for {typeof(TResponse)}");
            return (TResponse)convert.Invoke(null, [error])!;
        }

        return await next(cancellationToken);
    }

    // A rule's own refusal comes in its state (WithState); a rule of the library is one of the codes every form has.
    private static IReadOnlyList<FieldError> Fields(ValidationFailure failure)
    {
        if (failure.CustomState is DomainError { FieldErrors: { } own }) return own;
        var field = string.Join('.', failure.PropertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
        var text = failure.ErrorMessage;
        if (failure.CustomState is DomainError refusal) return [new FieldError(field, refusal.ErrorCode, refusal.Args, text)];
        int? Bound(string name) => failure.FormattedMessagePlaceholderValues.TryGetValue(name, out var value) && value is int or double or decimal ? Convert.ToInt32(value) : null;
        return (failure.ErrorCode switch
        {
            "NotEmptyValidator" => Invalid.Required(field, text),
            "MaximumLengthValidator" when Bound("MaxLength") is { } max => Invalid.TooLong(field, max, text),
            "InclusiveBetweenValidator" => Invalid.OutOfRange(field, text, Bound("From"), Bound("To")),
            "GreaterThanOrEqualValidator" => Invalid.OutOfRange(field, text, Bound("ComparisonValue")),
            // More than a whole number is that number and one.
            "GreaterThanValidator" => Invalid.OutOfRange(field, text, Bound("ComparisonValue") + 1),
            _ => DomainError.Of("validation.invalid", text).At(field),
        }).FieldErrors!;
    }
}
