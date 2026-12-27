using Application.Core.Mediatr.Requests;

namespace Application.Commands.User.Schedule.RenewCalendarKey;

// A new secret address of the user's calendar; the one before, if any, stops working.
public class RenewCalendarKeyCommand : UserRequest<string>;
