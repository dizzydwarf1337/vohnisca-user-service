using System.Text.Json.Serialization;


namespace Application.Core.Mediatr.Requests;

public class AdminRequest<T> : AuthorizedRequest<T>, IAdminRequest;

public interface IAdminRequest
{
    [JsonIgnore]
    bool IsSystemRequest { get; }

    [JsonIgnore]
    AuthorizeData AuthorizeData { get; set; }
}