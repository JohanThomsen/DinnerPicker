using DinnerPicker.Data.Picking;

namespace DinnerPicker.Web.Picking;

public static class CountEndpoint
{
    /// <summary>
    /// GET /pick/count?include=rice&amp;include=pasta&amp;exclude=fish. Answers { count }, how many recipes pass.
    /// </summary>
    public static void MapPickCount(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/pick/count", async (
            string[] include, string[] exclude, PickSessionService sessions, CancellationToken cancellationToken) =>
            Results.Ok(new { count = await sessions.CountAsync(new PickFilter(include, exclude), cancellationToken) }));
}
