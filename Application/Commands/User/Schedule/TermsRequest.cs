using Application.Core.Mediatr.Requests;
using Domain.Common;
using Domain.Models.Schedule;
using FluentValidation;

namespace Application.Commands.User.Schedule;

// What a session is planned with and changed by, whole.
public abstract class TermsRequest<T> : UserRequest<T>
{
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public string? Place { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    // IANA: "Europe/Warsaw".
    public string TimeZone { get; set; }
    public int Minutes { get; set; }
    public int? MinPlayers { get; set; }
    public int? AnswerHours { get; set; }

    public SessionTerms Terms() => new()
    {
        Title = Title?.Trim() ?? "", Notes = Notes?.Trim() ?? "", Place = Place?.Trim() ?? "",
        Minutes = Minutes, MinPlayers = MinPlayers, AnswerHours = AnswerHours,
    };
}

public abstract class TermsValidator<TRequest, T> : AbstractValidator<TRequest> where TRequest : TermsRequest<T>
{
    protected TermsValidator()
    {
        RuleFor(x => x.Title).MaximumLength(120);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Place).MaximumLength(300);
        RuleFor(x => x.Minutes).InclusiveBetween(15, 24 * 60);
        RuleFor(x => x.MinPlayers).InclusiveBetween(1, 20);
        RuleFor(x => x.AnswerHours).InclusiveBetween(1, 14 * 24);
        RuleFor(x => x.TimeZone).MustBeTimeZone();
    }
}

public static class ScheduleRules
{
    private static readonly DomainError UnknownZone = DomainError.Of("validation.invalid", "Unknown time zone", 422);

    public static IRuleBuilderOptions<T, string> MustBeTimeZone<T>(this IRuleBuilder<T, string> rule)
        => rule.Must(z => LocalTime.Knows(z)).WithMessage(UnknownZone.Message).WithState(_ => UnknownZone);
}
