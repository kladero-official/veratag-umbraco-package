using Kladero.VeraTag.Umbraco.Errors;
using Microsoft.AspNetCore.Http;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;

namespace Kladero.VeraTag.Umbraco.Api;

public sealed class AdminAuthorization(IBackOfficeSecurityAccessor security)
{
    public IUser Require(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated != true || !context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || security.BackOfficeSecurity?.CurrentUser is not { } user)
            throw new VeraTagError(VeraTagErrorCode.InvalidAdminRequestError, 401, "Backoffice authorization is required.", "request", "Authorization");
        if (!user.Groups.Any(group => string.Equals(group.Alias, "admin", StringComparison.Ordinal)))
            throw new VeraTagError(VeraTagErrorCode.InvalidAdminRequestError, 403, "Administrator access is required.", "request", "Authorization");
        return user;
    }
}
