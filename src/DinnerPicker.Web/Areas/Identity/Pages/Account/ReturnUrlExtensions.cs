using Microsoft.AspNetCore.Mvc;

namespace DinnerPicker.Web.Areas.Identity.Pages.Account;

public static class ReturnUrlExtensions
{
    /// <summary>Where to go after signing in: the page asked for if it is on this site, else the recipe list.</summary>
    public static string LocalOrRecipes(this IUrlHelper url, string? returnUrl) =>
        url.IsLocalUrl(returnUrl) ? returnUrl! : "/recipes";
}
