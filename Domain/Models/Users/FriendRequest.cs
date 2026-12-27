using Domain.Common;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;

namespace Domain.Models.Users;

public class FriendRequest
{
    public Guid Id { get; init; }
    
    public Guid SentBy { get; init; }
    
    public Guid SentTo { get; init; }
    
    public DateTime SentAt { get; init; }
    
    public DateTime? StatusChangedAt { get; private set; }
    
    public FriendRequestStatus Status { get; private set; }
    
    public virtual User SentByUser { get; set; }
    
    public virtual User SentToUser { get; set; }

    public static Either<Error, FriendRequest> Create(Guid sentBy, Guid sentTo)
    {
        if (sentBy == sentTo)
            return Refusal.RequestToYourself;

        return new FriendRequest
        {
            Id = Guid.NewGuid(),
            SentBy = sentBy,
            SentTo = sentTo,
            SentAt = DateTime.UtcNow,
            Status = FriendRequestStatus.Pending,
        };
    }

    public Either<Error, FriendRequest> Accept()
    {
        if (Status == FriendRequestStatus.Accepted)
            return Refusal.RequestDecided("Friend request already accepted.");
        if (Status != FriendRequestStatus.Pending)
            return Refusal.RequestDecided("You cannot accept non pending request.");
        
        StatusChangedAt = DateTime.UtcNow;
        Status = FriendRequestStatus.Accepted;
        return this;
    }

    public Either<Error, FriendRequest> Reject()
    {
        if (Status == FriendRequestStatus.Rejected)
            return Refusal.RequestDecided("Friend request already rejected.");
        if (Status != FriendRequestStatus.Pending)
            return Refusal.RequestDecided("You cannot reject non pending request.");
        
        StatusChangedAt = DateTime.UtcNow;
        Status = FriendRequestStatus.Rejected;
        return this;
    }

    public Either<Error, FriendRequest> Cancel()
    {
        if (Status == FriendRequestStatus.Cancelled)
            return Refusal.RequestDecided("Friend request already cancelled.");
        if (Status != FriendRequestStatus.Pending)
            return Refusal.RequestDecided("You cannot cancel non pending request.");

        StatusChangedAt = DateTime.UtcNow;
        Status = FriendRequestStatus.Cancelled;
        return this;
    }

    public Either<Error, FriendRequest> Delete()
    {
        if (Status == FriendRequestStatus.Deleted)
            return Refusal.RequestNotFound("Friend request not found.");
        if (Status == FriendRequestStatus.Pending)
            return Refusal.RequestStillPending;

        StatusChangedAt = DateTime.UtcNow;
        Status = FriendRequestStatus.Deleted;
        return this;
    }
}