using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DinnerPicker.Tests;

/// <summary>The shell around every page: the theme before the first paint, the light/dark button and the menus.</summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class LayoutTests(DatabaseFixture database) : IDisposable
{
    private readonly WebApplicationFactory<Program> _site = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Default", database.ConnectionString));

    [Theory]
    [InlineData("/")]
    [InlineData("/recipes")]
    [InlineData("/Identity/Account/Login")]
    public async Task Stored_theme_is_applied_before_anything_is_painted(string path)
    {
        var html = await _site.CreateClient().GetStringAsync(path);

        var script = html.IndexOf("applyTheme(storedTheme());", StringComparison.Ordinal);
        Assert.InRange(script, 0, html.IndexOf("rel=\"stylesheet\"", StringComparison.Ordinal));
        Assert.Contains("localStorage.getItem('theme')", html[..script]);
        // The script changes these, so they have to be there before it.
        Assert.Contains("data-theme-color=\"light\"", html[..script]);
        Assert.Contains("data-theme-color=\"dark\"", html[..script]);
    }

    [Fact]
    public async Task Theme_button_has_a_name_a_state_and_its_script()
    {
        var client = _site.CreateClient();
        var html = await client.GetStringAsync("/");

        var button = Regex.Match(html, "<button[^>]*id=\"theme-toggle\"[^>]*>").Value;
        Assert.Contains("aria-label=\"Dark mode\"", button);
        Assert.Contains("aria-pressed=\"false\"", button);

        var source = Regex.Match(html, "<script src=\"(/js/theme[^\"]*)\"").Groups[1].Value;
        Assert.Contains("'theme-toggle'", await client.GetStringAsync(source));
    }

    [Theory]
    [InlineData("/", "Home")]
    [InlineData("/recipes", "Recipes")]
    [InlineData("/pick", "Pick")]
    [InlineData("/Identity/Account/Login", "Account")]
    public async Task Bottom_bar_marks_the_current_page(string path, string current)
    {
        var html = await _site.CreateClient().GetStringAsync(path);

        var bar = Regex.Match(html, "<nav class=\"tab-bar.*?</nav>", RegexOptions.Singleline).Value;
        var tabs = Tab().Matches(bar);
        Assert.Equal(["Home", "Recipes", "Pick", "Account"], tabs.Select(tab => tab.Groups["text"].Value));
        Assert.Equal([current], tabs
            .Where(tab => tab.Groups["attributes"].Value.Contains("aria-current=\"page\""))
            .Select(tab => tab.Groups["text"].Value));
    }

    [Theory]
    [InlineData("/fonts/schibsted-grotesk.woff2")]
    [InlineData("/img/landing-light.webp")]
    [InlineData("/img/landing-dark.webp")]
    public async Task Font_and_photos_come_from_the_site_itself(string path)
    {
        Assert.Equal(HttpStatusCode.OK, (await _site.CreateClient().GetAsync(path)).StatusCode);
    }

    public void Dispose() => _site.Dispose();

    [GeneratedRegex("<a(?<attributes>[^>]*)>.*?</svg>(?<text>[^<]*)</a>", RegexOptions.Singleline)]
    private static partial Regex Tab();
}
