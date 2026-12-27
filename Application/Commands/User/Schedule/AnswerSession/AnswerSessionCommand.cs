using Application.Core.Mediatr.Requests;
using Domain.Models.Schedule.Enums;
using FluentValidation;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.AnswerSession;

public class AnswerSessionCommand : UserRequest<Unit>
{
    public Guid Id { get; set; }
    // Null takes it back.
    public AnswerKind? Answer { get; set; }
    public string? Comment { get; set; }
    // The same for the rest of the series.
    public bool Following { get; set; }
}

public class AnswerSessionCommandValidator : AbstractValidator<AnswerSessionCommand>
{
    public AnswerSessionCommandValidator()
    {
        RuleFor(x => x.Answer).IsInEnum();
        RuleFor(x => x.Comment).MaximumLength(300);
    }
}
