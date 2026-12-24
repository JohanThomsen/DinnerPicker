using System.Net;
using System.Text.Json;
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

    [Theory]
    [InlineData("icon", "/favicon", ".ico", "image/x-icon")]
    [InlineData("icon", "/favicon", ".svg", "image/svg+xml")]
    [InlineData("apple-touch-icon", "/apple-touch-icon", ".png", "image/png")]
    [InlineData("manifest", "/site", ".webmanifest", "application/manifest+json")]
    public async Task Head_links_the_icons_and_the_manifest(string rel, string start, string end, string type)
    {
        var client = _site.CreateClient();
        var html = await client.GetStringAsync("/");

        // The name may have a fingerprint in the middle.
        var link = Regex.Match(html, $"<link rel=\"{rel}\" href=\"({start}[^\"]*{Regex.Escape(end)})\"");
        Assert.True(link.Success, $"No {rel} link to {start}{end}");
        var response = await client.GetAsync(link.Groups[1].Value);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(type, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Manifest_names_the_site_and_icons_that_are_there()
    {
        var client = _site.CreateClient();
        using var manifest = JsonDocument.Parse(await client.GetStringAsync("/site.webmanifest"));

        Assert.Equal("DinnerPicker", manifest.RootElement.GetProperty("name").GetString());
        Assert.Equal("standalone", manifest.RootElement.GetProperty("display").GetString());
        var icons = manifest.RootElement.GetProperty("icons").EnumerateArray()
            .Select(icon => icon.GetProperty("src").GetString()).Distinct().ToList();
        Assert.Equal(["/icon-192.png", "/icon-512.png"], icons);
        foreach (var icon in icons)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(icon)).StatusCode);
        }
    }

    [Fact]
    public async Task Top_bar_has_the_logo_beside_the_name()
    {
        var html = await _site.CreateClient().GetStringAsync("/");

        var brand = Regex.Match(html, "<a class=\"brand\".*?</a>", RegexOptions.Singleline).Value;
        Assert.Matches("<svg class=\"logo\"[^>]*aria-hidden=\"true\"", brand);
        Assert.Contains("DinnerPicker", brand);
    }

    public void Dispose() => _site.Dispose();

    [GeneratedRegex("<a(?<attributes>[^>]*)>.*?</svg>(?<text>[^<]*)</a>", RegexOptions.Singleline)]
    private static partial Regex Tab();
}
