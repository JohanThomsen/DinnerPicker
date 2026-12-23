using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace DinnerPicker.Web.Areas.Identity;

public static class AccountOptions
{
    /// <summary>The claim that says whether Google has checked that the visitor owns the email.</summary>
    public const string EmailVerifiedClaim = "email_verified";

    /// <summary>What the account pages need from Identity, Google sign-in and the anti-forgery cookie.</summary>
    public static IServiceCollection ConfigureAccounts(this IServiceCollection services) => services
        // The user name is the email, so any character an email can have must do.
        .Configure<IdentityOptions>(options => options.User.AllowedUserNameCharacters = "")
        // As the sign-in cookies already are: secure whenever the site is reached over https.
        .Configure<AntiforgeryOptions>(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest)
        // Takes effect only when Program.cs registers Google.
        .Configure<GoogleOptions>(GoogleDefaults.AuthenticationScheme, options =>
        {
            options.ClaimActions.MapJsonKey(EmailVerifiedClaim, "email_verified");
            // Cancelled at Google, or came back too late: the callback finds no login and says so on the login page.
            options.Events.OnRemoteFailure = context =>
            {
                context.Response.Redirect("/Identity/Account/ExternalLogin?handler=Callback");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
}
