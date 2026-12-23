using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace DinnerPicker.Web.Areas.Identity;

public static class AccountOptions
{
    /// <summary>The claim that says whether Google has checked that the visitor owns the email.</summary>
    public const string EmailVerifiedClaim = "email_verified";

    /// <summary>Pages of Identity's own that only make sense once the site sends email.</summary>
    private static readonly string[] PagesThatSendEmail =
        ["/Account/ForgotPassword", "/Account/ResendEmailConfirmation", "/Account/Manage/Email"];

    /// <summary>What the account pages need from Identity, Google sign-in and the anti-forgery cookie.</summary>
    public static IServiceCollection ConfigureAccounts(this IServiceCollection services) => services
        .Configure<IdentityOptions>(options =>
        {
            // The user name is the email, so any character an email can have must do.
            options.User.AllowedUserNameCharacters = "";
            // A symbol is a hurdle at sign-up that the site does not need. Identity's other password rules stay.
            options.Password.RequireNonAlphanumeric = false;
        })
        .Configure<RazorPagesOptions>(options =>
        {
            foreach (var page in PagesThatSendEmail)
            {
                options.Conventions.AddAreaPageApplicationModelConvention(
                    "Identity", page, model => model.Filters.Add(new NotFoundWithoutEmail()));
            }
        })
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

    /// <summary>Email confirmation is on exactly when the site sends email, see the README.</summary>
    private sealed class NotFoundWithoutEmail : IResourceFilter
    {
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            var identity = context.HttpContext.RequestServices.GetRequiredService<IOptions<IdentityOptions>>().Value;
            if (!identity.SignIn.RequireConfirmedAccount)
            {
                context.Result = new NotFoundResult();
            }
        }

        public void OnResourceExecuted(ResourceExecutedContext context)
        {
        }
    }
}
