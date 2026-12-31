using Application.Core.Mediatr.Requests;
using Application.Core.Users;
using Domain.Models.Users.Enums;

namespace Application.Commands.User.Users.RateUser;

// Role: what the one rated was. Value: 1, -1, or 0 to take the vote back.
public class RateUserCommand : UserRequest<RateUserCommand.Result>
{
    public Guid UserId { get; set; }
    public PlayRole? Role { get; set; }
    public int Value { get; set; }

    public record Result(UserRating Rating);
}
