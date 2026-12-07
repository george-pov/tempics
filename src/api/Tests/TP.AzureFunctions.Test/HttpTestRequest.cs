using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace TP.AzureFunctions.Test;

internal static class HttpTestRequest
{
    private static readonly Guid DefaultUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static DefaultHttpContext Create(string? body = null, long? contentLength = null)
    {
        var context = new DefaultHttpContext();
        if (body is not null)
        {
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body), writable: false);
        }

        context.Request.ContentLength = contentLength;
        return context;
    }

    public static DefaultHttpContext SignedIn(
        string? body = null, long? contentLength = null, Guid? userId = null)
    {
        var context = Create(body, contentLength);
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("oid", (userId ?? DefaultUserId).ToString("D"))], "fixture"));
        return context;
    }
}
