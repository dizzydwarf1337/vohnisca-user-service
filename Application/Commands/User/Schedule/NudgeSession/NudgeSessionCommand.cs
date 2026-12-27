using Application.Core.Mediatr.Requests;

namespace Application.Commands.User.Schedule.NudgeSession;

// Asks once more those who haven't answered; says how many they are.
public class NudgeSessionCommand : UserRequest<int>
{
    public Guid Id { get; set; }
}
