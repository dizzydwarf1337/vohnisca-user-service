using Application.Core.Mediatr.Requests;
using FluentValidation;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.CancelSession;

public class CancelSessionCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
    public string? Reason { get; set; }
    // The rest of the series too, and it goes on no more.
    public bool Following { get; set; }
}

public class CancelSessionCommandValidator : AbstractValidator<CancelSessionCommand>
{
    public CancelSessionCommandValidator() => RuleFor(x => x.Reason).MaximumLength(500);
}
