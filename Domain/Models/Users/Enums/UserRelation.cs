namespace Domain.Models.Users.Enums;

// What a person is to the one who looks at them.
public enum UserRelation
{
    None,
    Self,
    Friend,
    RequestSent,
    RequestReceived,
    Blocked
}
