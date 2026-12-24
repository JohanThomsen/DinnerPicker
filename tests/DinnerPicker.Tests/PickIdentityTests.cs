using System.Security.Claims;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Http;

namespace DinnerPicker.Tests;

public class PickIdentityTests
{
    private const string Token = "0123456789abcdef0123456789abcdef";

    [Fact]
    public void Logged_in_visitor_is_their_account_and_gets_no_cookie()
    {
        var context = WithCookie(Token);
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-1")], "test"));

        Assert.Equal(PickerKey.User("user-1"), PickIdentity.Current(context));
        Assert.Equal(0, context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void Guest_is_known_by_the_cookie()
    {
        var context = WithCookie(Token);

        Assert.Equal(PickerKey.Guest(Token), PickIdentity.Current(context));
        Assert.Equal(0, context.Response.Headers.SetCookie.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("made-up")]
    public void New_guest_gets_one_long_lived_cookie(string? cookie)
    {
        var context = cookie is null ? new DefaultHttpContext() : WithCookie(cookie);
        context.Request.Scheme = "https";

        var guest = PickIdentity.Current(context);

        Assert.Equal(guest, PickIdentity.Current(context));
        Assert.Matches("^[0-9a-f]{32}$", guest.GuestToken);
        var header = Assert.Single(context.Response.Headers.SetCookie)!;
        Assert.StartsWith($"{PickIdentity.CookieName}={guest.GuestToken};", header);
        Assert.Contains("max-age=31536000", header);
        Assert.Contains("httponly", header);
        Assert.Contains("samesite=lax", header);
        Assert.Contains("secure", header);
    }

    private static DefaultHttpContext WithCookie(string value)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{PickIdentity.CookieName}={value}";
        return context;
    }
}
