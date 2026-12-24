using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Pages.Pick;

public class ResultsModel(PickSessionService sessions) : PageModel
{
    public PickResults Results { get; private set; } = null!;

    /// <summary>The visitor in this session, who may choose when they are its creator. Null until they join.</summary>
    public PickPerson? Me { get; private set; }

    public async Task<IActionResult> OnGetAsync(string code, CancellationToken cancellationToken)
    {
        if (await sessions.ResultsAsync(code, cancellationToken) is not { } results)
        {
            return NotFound();
        }

        Results = results;
        Me = await sessions.FindPersonAsync(code, PickIdentity.Current(HttpContext), cancellationToken);
        return Page();
    }
}
