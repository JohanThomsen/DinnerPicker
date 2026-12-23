using Microsoft.AspNetCore.Identity;

namespace DinnerPicker.Data.Entities;

public class ApplicationUser : IdentityUser
{
    public List<Favourite> Favourites { get; } = [];
    public List<Rating> Ratings { get; } = [];
}
