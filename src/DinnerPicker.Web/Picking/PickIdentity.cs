using System.Security.Claims;
using System.Security.Cryptography;
using DinnerPicker.Data.Picking;

namespace DinnerPicker.Web.Picking;

/// <summary>Says who the visitor is in a pick session: their account, or this browser for guests.</summary>
public static class PickIdentity
{
    public const string CookieName = "DinnerPicker.Guest";

    private const int TokenLength = 32;

    /// <summary>The logged-in user, else the guest that this browser's cookie names. Sets the cookie when missing.</summary>
    public static PickerKey Current(HttpContext context)
    {
        if (context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId)
        {
            return PickerKey.User(userId);
        }

        if (context.Request.Cookies[CookieName] is { Length: TokenLength } token && token.All(char.IsAsciiHexDigitLower))
        {
            return PickerKey.Guest(token);
        }

        // A second call in the same request must give the same guest: the cookie only comes back with the next one.
        if (context.Items[CookieName] is not string newToken)
        {
            newToken = RandomNumberGenerator.GetHexString(TokenLength, lowercase: true);
            context.Items[CookieName] = newToken;
            context.Response.Cookies.Append(CookieName, newToken, new CookieOptions
            {
                MaxAge = TimeSpan.FromDays(365),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = context.Request.IsHttps,
            });
        }

        return PickerKey.Guest(newToken);
    }
}
