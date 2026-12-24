using DinnerPicker.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DinnerPicker.Data;

public class DinnerPickerDbContext(DbContextOptions<DinnerPickerDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    /// <summary>PostgreSQL text search configuration of recipes.search_vector. Queries must use the same one.</summary>
    public const string SearchConfig = "danish";

    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<Favourite> Favourites => Set<Favourite>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<PickSession> PickSessions => Set<PickSession>();
    public DbSet<PickParticipant> PickParticipants => Set<PickParticipant>();
    public DbSet<PickedRecipe> PickedRecipes => Set<PickedRecipe>();
    public DbSet<SwipeEvent> SwipeEvents => Set<SwipeEvent>();
    public DbSet<RecipeSwipeStats> RecipeSwipeStats => Set<RecipeSwipeStats>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(DinnerPickerDbContext).Assembly);
    }
}
