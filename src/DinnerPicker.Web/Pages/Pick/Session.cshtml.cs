using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Pages.Pick;

public class SessionModel(PickSessionService sessions) : PageModel
{
    public PickSessionDetails Session { get; private set; } = null!;

    /// <summary>The visitor in this session, with their swipes so far. Null until they join.</summary>
    public PickPerson? Me { get; private set; }

    public async Task<IActionResult> OnGetAsync(string code, CancellationToken cancellationToken)
    {
        if (await sessions.GetAsync(code, cancellationToken) is not { } session)
        {
            return NotFound();
        }

        Session = session;
        Me = await sessions.FindPersonAsync(code, PickIdentity.Current(HttpContext), cancellationToken);
        return Page();
    }
}
