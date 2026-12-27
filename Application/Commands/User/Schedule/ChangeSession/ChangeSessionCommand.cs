using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Schedule.ChangeSession;

public class ChangeSessionCommand : TermsRequest<Unit>
{
    public Guid Id { get; set; }
    // With the ones after it in its series: they move by as much.
    public bool Following { get; set; }
}

public class ChangeSessionCommandValidator : TermsValidator<ChangeSessionCommand, Unit>;
