using System.Reflection;
using System.Security.Claims;
using Application.Core.Mediatr.Requests;
using Domain.Common;
using LanguageExt.Common;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Core.Mediatr.Behaviors;

// On IAdminRequest, not AdminRequest<TResponse>: the response is Either<Error, T>, never the T of the request, and such a
// constraint was never met, so the check was never made.
public class AdminAuthorizationBehavior<TRequest, TResponse>(IHttpContextAccessor httpContextAccessor) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IAdminRequest
{
    private static readonly string[] Roles = ["admin", "super_admin"];

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request.IsSystemRequest)
            return await next(cancellationToken);

        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity is not { IsAuthenticated: true } || !Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
            return Refuse(Refusal.Unauthorized("Authentication required."));
        if (user.FindFirst(ClaimTypes.Role)?.Value is not { } role || !Roles.Contains(role))
            return Refuse(Refusal.Forbidden);

        request.AuthorizeData = new AuthorizeData(userId, role, string.Empty);
        return await next(cancellationToken);
    }

    private static TResponse Refuse(Error error)
        => (TResponse)(typeof(TResponse).GetMethod("op_Implicit", BindingFlags.Static | BindingFlags.Public, [typeof(Error)])
            ?? throw new InvalidOperationException($"Cannot create error response for type {typeof(TResponse).Name}")).Invoke(null, [error])!;
}
