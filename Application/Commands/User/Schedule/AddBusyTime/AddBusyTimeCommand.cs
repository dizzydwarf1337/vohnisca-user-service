using Application.Core.Mediatr.Requests;
using FluentValidation;

namespace Application.Commands.User.Schedule.AddBusyTime;

public class AddBusyTimeCommand : UserRequest<Guid>
{
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public string? Note { get; set; }
}

public class AddBusyTimeCommandValidator : AbstractValidator<AddBusyTimeCommand>
{
    public AddBusyTimeCommandValidator()
    {
        RuleFor(x => x.To).Must((x, to) => to > x.From && to - x.From <= TimeSpan.FromDays(366));
        RuleFor(x => x.Note).MaximumLength(200);
    }
}
