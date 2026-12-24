using System.Net;
using System.Net.Http.Json;
using System.Text;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DinnerPicker.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class PickPagesTests(DatabaseFixture database) : IDisposable
{
    private const string Token = "0123456789abcdef0123456789abcdef";

    private readonly WebApplicationFactory<Program> _site = PickRecipes.CreateSite(database);

    [Fact]
    public async Task Pages_answer_and_load_their_stylesheet()
    {
        var code = await StartAsync();
        var browser = _site.CreateClient();

        Assert.Contains("href=\"/pick\"", await browser.GetStringAsync("/"));
        foreach (var (path, heading) in new[]
            { ("/pick", "Pick dinner"), ($"/pick/{code}", "Swipe"), ($"/pick/{code}/results", "Results") })
        {
            var page = await browser.GetStringAsync(path);
            Assert.Contains($"<h1>{heading}</h1>", page);
            Assert.Contains("/css/pick.", page);
        }

        var stylesheet = await browser.GetAsync("/css/pick.css");
        Assert.Equal(HttpStatusCode.OK, stylesheet.StatusCode);
        Assert.Equal("text/css", stylesheet.Content.Headers.ContentType!.MediaType);
    }

    [Theory]
    [InlineData("/pick/nosuch22")]
    [InlineData("/pick/nosuch22/results")]
    public async Task Unknown_session_is_not_found(string path)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _site.CreateClient().GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Participant_swipes()
    {
        var code = await StartAsync();
        var recipe = await FirstRecipeAsync(code);

        var response = await SwipeAsync(code, new { recipeId = recipe, liked = true });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var scope = _site.Services.CreateScope();
        var me = await scope.ServiceProvider.GetRequiredService<PickSessionService>()
            .FindPersonAsync(code, PickerKey.Guest(Token));
        Assert.Equal(new Dictionary<long, bool> { [recipe] = true }, me!.Swipes);
    }

    [Fact]
    public async Task Swipe_that_cannot_be_saved_says_why()
    {
        var code = await StartAsync();
        var swipe = new { recipeId = await FirstRecipeAsync(code), liked = true };

        Assert.Equal(HttpStatusCode.NotFound, (await SwipeAsync("nosuch22", swipe)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SwipeAsync(code, swipe, token: new string('f', 32))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SwipeAsync(code, new { recipeId = 0, liked = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SwipeAsync(code, new { swipe.recipeId })).StatusCode);
    }

    [Fact]
    public async Task Swipe_from_a_form_on_another_site_is_refused()
    {
        var code = await StartAsync();
        var form = new StringContent($$"""{"recipeId": {{await FirstRecipeAsync(code)}}, "liked": true}""", Encoding.UTF8, "text/plain");

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await PostAsync(code, form, Token)).StatusCode);
    }

    public void Dispose() => _site.Dispose();

    /// <summary>A session that the guest with <see cref="Token"/> started.</summary>
    private async Task<string> StartAsync()
    {
        await _site.SeedAsync(PickRecipes.Many(3, "Ret", "1 porre"));
        using var scope = _site.Services.CreateScope();
        var code = await scope.ServiceProvider.GetRequiredService<PickSessionService>()
            .CreateAsync(new PickFilter([], []), 25, PickerKey.Guest(Token), "Anna");
        return code!;
    }

    private async Task<long> FirstRecipeAsync(string code)
    {
        using var scope = _site.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<PickSessionService>().GetAsync(code))!.Cards[0].RecipeId;
    }

    private Task<HttpResponseMessage> SwipeAsync(string code, object swipe, string token = Token) =>
        PostAsync(code, JsonContent.Create(swipe), token);

    private Task<HttpResponseMessage> PostAsync(string code, HttpContent content, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/pick/{code}/swipes") { Content = content };
        request.Headers.Add("Cookie", $"{PickIdentity.CookieName}={token}");
        return _site.CreateClient().SendAsync(request);
    }
}
