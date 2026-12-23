using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using DinnerPicker.Data.Entities;
using DinnerPicker.Web.Areas.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed partial class AccountTests(DatabaseFixture database) : IDisposable
{
    private const string Register = "/Identity/Account/Register";
    private const string Login = "/Identity/Account/Login";
    private const string Logout = "/Identity/Account/Logout";
    private const string NeedsAccount = "/Identity/Account/Manage/ChangePassword";
    private const string GoogleCallback = "/Identity/Account/ExternalLogin?handler=Callback";
    private const string Password = "Dinner-4-two";

    private readonly WebApplicationFactory<Program> _site = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Default", database.ConnectionString)
            .UseSetting("Authentication:Google:ClientId", ""));

    private readonly string _email = $"cook-{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task Sign_up_log_out_and_log_in_again()
    {
        var browser = Browser(_site);
        AssertRedirect(Login, await browser.GetAsync(NeedsAccount));

        AssertRedirect("/recipes", await SignUpAsync(browser, _email));
        var page = await browser.GetAsync(NeedsAccount);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains(_email, await page.Content.ReadAsStringAsync());

        AssertRedirect("/", await PostAsync(browser, "/", Logout));
        AssertRedirect(Login, await browser.GetAsync(NeedsAccount));

        AssertRedirect("/recipes", await LogInAsync(browser, Password));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(NeedsAccount)).StatusCode);
    }

    [Theory]
    [InlineData("/Identity/Account/Manage", "/Identity/Account/Manage")]
    [InlineData("https://example.com/", "/recipes")]
    public async Task Return_url_is_followed_only_within_the_site(string returnUrl, string expected)
    {
        var path = $"{Register}?returnUrl={Uri.EscapeDataString(returnUrl)}";

        AssertRedirect(expected, await SignUpAsync(Browser(_site), _email, path));
    }

    [Theory]
    [InlineData(Register, "/recipes")]
    [InlineData(Login, "/recipes")]
    [InlineData($"{Login}?returnUrl=%2F", "/")]
    public async Task Logged_in_visitor_is_sent_on_from_the_login_and_sign_up_pages(string path, string expected)
    {
        var browser = Browser(_site);
        await SignUpAsync(browser, _email);

        AssertRedirect(expected, await browser.GetAsync(path));
    }

    [Theory]
    [InlineData("/Identity/Account/ForgotPassword")]
    [InlineData("/Identity/Account/ResendEmailConfirmation")]
    public async Task Pages_that_send_email_exist_only_with_email_confirmation_on(string path)
    {
        var browser = Browser(_site);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(path)).StatusCode);
        var post = await PostAsync(browser, Login, path, ("Input.Email", _email));
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);

        await using var withEmail = _site.WithWebHostBuilder(host => host.ConfigureServices(services => services
            .Configure<IdentityOptions>(options => options.SignIn.RequireConfirmedAccount = true)));
        Assert.Equal(HttpStatusCode.OK, (await Browser(withEmail).GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Email_address_cannot_be_changed_while_nothing_sends_the_link()
    {
        const string page = "/Identity/Account/Manage/Email";
        var browser = Browser(_site);
        await SignUpAsync(browser, _email);

        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(page)).StatusCode);
        var post = await PostAsync(
            browser, NeedsAccount, $"{page}?handler=ChangeEmail", ("Input.NewEmail", $"new-{_email}"));
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
    }

    [Fact]
    public async Task Email_with_unusual_characters_can_sign_up() =>
        AssertRedirect("/recipes", await SignUpAsync(Browser(_site), $"søren.o'{_email}"));

    [Fact]
    public async Task Password_needs_no_symbol() =>
        AssertRedirect("/recipes", await SignUpAsync(Browser(_site), _email, password: "Abcdef1"));

    [Theory]
    [InlineData("Abcdefg", "Passwords must have at least one digit")]
    [InlineData("abcdef1", "Passwords must have at least one uppercase")]
    [InlineData("ABCDEF1", "Passwords must have at least one lowercase")]
    [InlineData("Abcd1", "Passwords must be at least 6 characters")]
    public async Task Password_that_breaks_another_rule_is_refused(string password, string message)
    {
        var response = await SignUpAsync(Browser(_site), _email, password: password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Taken_email_is_reported_once()
    {
        await SignUpAsync(Browser(_site), _email);

        var html = await (await SignUpAsync(Browser(_site), _email)).Content.ReadAsStringAsync();

        Assert.Single(Regex.Matches(html, "is already taken"));
    }

    [Fact]
    public async Task Account_locks_after_five_wrong_passwords()
    {
        await SignUpAsync(Browser(_site), _email);
        var browser = Browser(_site);
        for (var i = 0; i < 4; i++)
        {
            var html = await (await LogInAsync(browser, "wrong")).Content.ReadAsStringAsync();
            Assert.Contains("Wrong email or password.", html);
        }

        AssertRedirect("/Identity/Account/Lockout", await LogInAsync(browser, "wrong"));
        AssertRedirect("/Identity/Account/Lockout", await LogInAsync(browser, Password));
    }

    [Theory]
    [InlineData(Register)]
    [InlineData(Login)]
    [InlineData(Logout)]
    public async Task Post_without_antiforgery_token_is_refused(string path)
    {
        var browser = Browser(_site);
        await SignUpAsync(browser, _email);

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync(path, null)).StatusCode);
    }

    [Theory]
    [InlineData(Register)]
    [InlineData(Login)]
    public async Task Google_button_shows_only_when_configured(string path)
    {
        const string button = "Continue with Google";

        Assert.DoesNotContain(button, await Browser(_site).GetStringAsync(path));
        await using var withGoogle = WithGoogle();
        Assert.Contains(button, await Browser(withGoogle).GetStringAsync(path));
    }

    [Fact]
    public async Task Google_button_leads_to_google_and_back_to_the_documented_address()
    {
        await using var site = WithGoogle();

        var response = await PostAsync(
            Browser(site), Login, "/Identity/Account/ExternalLogin", ("provider", "Google"));

        Assert.Equal("accounts.google.com", response.Headers.Location!.Host);
        Assert.Contains(Uri.EscapeDataString("http://localhost/signin-google"), response.Headers.Location.Query);
    }

    [Fact]
    public async Task First_google_sign_in_makes_an_account_and_the_next_one_uses_it()
    {
        await using var site = WithGoogle();
        for (var i = 0; i < 2; i++)
        {
            var browser = Browser(site);
            await browser.GetAsync(ReturnFromGoogle(_email));

            AssertRedirect("/recipes", await browser.GetAsync(GoogleCallback));
            Assert.Contains(_email, await browser.GetStringAsync("/"));
        }

        using var scope = site.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Single(await users.GetLoginsAsync((await users.FindByEmailAsync(_email))!));
    }

    [Fact]
    public async Task Cancelling_at_google_leads_back_to_the_login_page()
    {
        await using var site = WithGoogle();
        var browser = Browser(site);

        AssertRedirect("/Identity/Account/ExternalLogin", await browser.GetAsync("/signin-google?error=access_denied"));
        AssertRedirect(Login, await browser.GetAsync(GoogleCallback));
        Assert.Contains("Please try again.", await browser.GetStringAsync(Login));
    }

    [Fact]
    public async Task Google_email_that_is_not_verified_makes_no_account()
    {
        await using var site = WithGoogle();
        var browser = Browser(site);
        await browser.GetAsync(ReturnFromGoogle(_email, verified: false));

        AssertRedirect(Login, await browser.GetAsync(GoogleCallback));
        AssertRedirect(Login, await browser.GetAsync(NeedsAccount));
    }

    [Fact]
    public async Task Logging_out_twice_just_leads_to_the_front_page()
    {
        var browser = Browser(_site);

        AssertRedirect("/", await PostAsync(browser, Logout, Logout));
    }

    [Fact]
    public async Task Too_long_email_is_a_form_error()
    {
        var response = await SignUpAsync(Browser(_site), $"{new string('a', 250)}@example.com");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("maximum length of 256", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Google_does_not_take_over_an_account_with_the_same_email()
    {
        await using var site = WithGoogle();
        await SignUpAsync(Browser(site), _email);
        var browser = Browser(site);
        await browser.GetAsync(ReturnFromGoogle(_email));

        AssertRedirect(Login, await browser.GetAsync(GoogleCallback));
        Assert.Contains("There is already an account", await browser.GetStringAsync(Login));
        AssertRedirect(Login, await browser.GetAsync(NeedsAccount));
    }

    [Fact]
    public async Task With_email_confirmation_on_the_account_waits_for_the_link()
    {
        var outbox = new Outbox();
        await using var site = _site.WithWebHostBuilder(host => host.ConfigureServices(services => services
            .AddSingleton<IEmailSender<ApplicationUser>>(outbox)
            .Configure<IdentityOptions>(options => options.SignIn.RequireConfirmedAccount = true)));
        var browser = Browser(site);

        AssertRedirect("/Identity/Account/RegisterConfirmation", await SignUpAsync(browser, _email));
        var refused = await LogInAsync(browser, Password);
        Assert.Contains("Confirm your email first", await refused.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(Assert.Single(outbox.Links))).StatusCode);
        AssertRedirect("/recipes", await LogInAsync(browser, Password));
    }

    public void Dispose() => _site.Dispose();

    private static HttpClient Browser(WebApplicationFactory<Program> site) =>
        site.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static Task<HttpResponseMessage> SignUpAsync(
        HttpClient browser, string email, string path = Register, string password = Password) =>
        PostAsync(browser, path, path,
            ("Input.Email", email), ("Input.Password", password), ("Input.ConfirmPassword", password));

    private Task<HttpResponseMessage> LogInAsync(HttpClient browser, string password) =>
        PostAsync(browser, Login, Login, ("Input.Email", _email), ("Input.Password", password));

    /// <summary>Posts a form with the anti-forgery token of the page it is on.</summary>
    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient browser, string page, string action, params (string Name, string Value)[] fields)
    {
        var token = AntiforgeryToken().Match(await browser.GetStringAsync(page)).Groups[1].Value;
        return await browser.PostAsync(action, new FormUrlEncodedContent(
            fields.Append(("__RequestVerificationToken", token))
                .Select(field => KeyValuePair.Create(field.Item1, field.Item2))));
    }

    private static void AssertRedirect(string path, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(path, new Uri(new Uri("http://localhost"), response.Headers.Location!).AbsolutePath);
    }

    /// <summary>The site with Google sign-in on, and <see cref="ReturnFromGoogle"/> in place of Google itself.</summary>
    private WebApplicationFactory<Program> WithGoogle() => _site.WithWebHostBuilder(host => host
        .UseSetting("Authentication:Google:ClientId", "test-id")
        .UseSetting("Authentication:Google:ClientSecret", "not-a-secret")
        .ConfigureServices(services => services.AddSingleton<IStartupFilter, FakeGoogle>()));

    private static string ReturnFromGoogle(string email, bool verified = true) =>
        $"/fake-google?email={email}&verified={verified}";

    /// <summary>Leaves the visitor with the cookie that the Google handler sets once Google has approved.</summary>
    private sealed class FakeGoogle : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Not Map: it would move the path base, and with it the path of the cookie.
            app.MapWhen(context => context.Request.Path == "/fake-google", google => google.Run(context =>
            {
                var email = context.Request.Query["email"].ToString();
                var identity = new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, $"google-{email}"), new Claim(ClaimTypes.Email, email),
                        new Claim(AccountOptions.EmailVerifiedClaim, context.Request.Query["verified"].ToString())], "Google");
                var properties = new AuthenticationProperties { Items = { ["LoginProvider"] = "Google" } };
                return context.SignInAsync(IdentityConstants.ExternalScheme, new ClaimsPrincipal(identity), properties);
            }));
            next(app);
        };
    }

    private sealed class Outbox : IEmailSender<ApplicationUser>
    {
        public List<string> Links { get; } = [];

        public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink)
        {
            Links.Add(WebUtility.HtmlDecode(confirmationLink));
            return Task.CompletedTask;
        }

        public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) => Task.CompletedTask;

        public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) => Task.CompletedTask;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
