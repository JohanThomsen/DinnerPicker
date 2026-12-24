using DinnerPicker.Data.Picking;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DinnerPicker.Web.Pages.Pick;

public class IndexModel : PageModel
{
    public IReadOnlyList<FoodType> FoodTypes => Data.Picking.FoodTypes.All;
}
