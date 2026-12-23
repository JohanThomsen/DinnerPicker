using System.Security.Claims;
using DinnerPicker.Data.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Areas.Identity.Pages.Account;

/// <summary>
/// Sign-in through an external provider (Google). A first visit creates the account from the provider's email.
/// </summary>
public class ExternalLoginModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : PageModel
{
    [TempData]
    public string? ErrorMessage { get; set; }

    public IActionResult OnGet() => RedirectToPage("./Login");

    public async Task<IActionResult> OnPostAsync(string? provider, string? returnUrl = null)
    {
        var providers = await signInManager.GetExternalAuthenticationSchemesAsync();
        if (!providers.Any(p => p.Name == provider))
        {
            return RedirectToPage("./Login", new { returnUrl });
        }

        var callback = Url.Page("./ExternalLogin", "Callback", new { returnUrl });
        return Challenge(signInManager.ConfigureExternalAuthenticationProperties(provider, callback), provider!);
    }

    public async Task<IActionResult> OnGetCallbackAsync(string? returnUrl = null)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            return BackToLogin("That didn't work. Please try again.", returnUrl);
        }

        var signIn = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (signIn.Succeeded)
        {
            return LocalRedirect(Url.LocalOrRecipes(returnUrl));
        }

        if (signIn.IsLockedOut)
        {
            return RedirectToPage("./Lockout");
        }

        if (signIn.IsNotAllowed)
        {
            return BackToLogin("Confirm your email first, with the link we sent you.", returnUrl);
        }

        return await SignUpAsync(info, returnUrl);
    }

    private async Task<IActionResult> SignUpAsync(ExternalLoginInfo info, string? returnUrl)
    {
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email))
        {
            return BackToLogin($"{info.ProviderDisplayName} didn't share your email, and an account needs one.", returnUrl);
        }

        if (!bool.TryParse(info.Principal.FindFirstValue(AccountOptions.EmailVerifiedClaim), out var verified) || !verified)
        {
            return BackToLogin($"{info.ProviderDisplayName} hasn't confirmed that {email} is yours.", returnUrl);
        }

        // Never attach to an existing account by email alone: whoever made it may not own the address.
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return BackToLogin(
                $"There is already an account for {email}. Log in with its password, then add {info.ProviderDisplayName} by clicking your email at the top.",
                returnUrl);
        }

        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user);
        if (result.Succeeded)
        {
            result = await userManager.AddLoginAsync(user, info);
        }

        if (!result.Succeeded)
        {
            return BackToLogin(string.Join(" ", result.Errors.Select(e => e.Description)), returnUrl);
        }

        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        await signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);
        return LocalRedirect(Url.LocalOrRecipes(returnUrl));
    }

    private RedirectToPageResult BackToLogin(string message, string? returnUrl)
    {
        ErrorMessage = message;
        return RedirectToPage("./Login", new { returnUrl });
    }
}
