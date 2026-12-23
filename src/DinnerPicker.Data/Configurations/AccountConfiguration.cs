using DinnerPicker.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DinnerPicker.Data.Configurations;

internal class AccountConfiguration :
    IEntityTypeConfiguration<ApplicationUser>,
    IEntityTypeConfiguration<IdentityRole>,
    IEntityTypeConfiguration<IdentityUserClaim<string>>,
    IEntityTypeConfiguration<IdentityUserLogin<string>>,
    IEntityTypeConfiguration<IdentityUserToken<string>>,
    IEntityTypeConfiguration<IdentityUserRole<string>>,
    IEntityTypeConfiguration<IdentityRoleClaim<string>>,
    IEntityTypeConfiguration<Favourite>,
    IEntityTypeConfiguration<Rating>
{
    // AddDefaultIdentity sets this length through options that only the site has. Fixing it here keeps the model
    // the same for the site, the importer and the tests.
    private const int IdentityKeyLength = 128;

    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("users");
        builder.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
        builder.HasIndex(u => u.NormalizedEmail).HasDatabaseName("ix_users_normalized_email");
    }

    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        builder.ToTable("roles");
        builder.HasIndex(r => r.NormalizedName).HasDatabaseName("ix_roles_normalized_name");
    }

    public void Configure(EntityTypeBuilder<IdentityUserClaim<string>> builder) => builder.ToTable("user_claims");

    public void Configure(EntityTypeBuilder<IdentityUserLogin<string>> builder)
    {
        builder.ToTable("user_logins");
        builder.Property(l => l.LoginProvider).HasMaxLength(IdentityKeyLength);
        builder.Property(l => l.ProviderKey).HasMaxLength(IdentityKeyLength);
    }

    public void Configure(EntityTypeBuilder<IdentityUserToken<string>> builder)
    {
        builder.ToTable("user_tokens");
        builder.Property(t => t.LoginProvider).HasMaxLength(IdentityKeyLength);
        builder.Property(t => t.Name).HasMaxLength(IdentityKeyLength);
    }

    public void Configure(EntityTypeBuilder<IdentityUserRole<string>> builder) => builder.ToTable("user_roles");

    public void Configure(EntityTypeBuilder<IdentityRoleClaim<string>> builder) => builder.ToTable("role_claims");

    public void Configure(EntityTypeBuilder<Favourite> builder)
    {
        builder.ToTable("favourites");
        builder.HasKey(f => new { f.UserId, f.RecipeId });
        builder.Property(f => f.CreatedAt).HasDefaultValueSql("now()");
        builder.HasOne(f => f.User).WithMany(u => u.Favourites).HasForeignKey(f => f.UserId);

        // Restrict: removing a recipe must never silently remove what people saved.
        builder.HasOne(f => f.Recipe).WithMany(r => r.Favourites).HasForeignKey(f => f.RecipeId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Rating> builder)
    {
        builder.ToTable("ratings", t => t.HasCheckConstraint(
            "ck_ratings_stars", $"stars BETWEEN {Rating.MinStars} AND {Rating.MaxStars}"));
        builder.HasKey(r => new { r.UserId, r.RecipeId });
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(r => r.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasOne(r => r.User).WithMany(u => u.Ratings).HasForeignKey(r => r.UserId);
        builder.HasOne(r => r.Recipe).WithMany(r => r.Ratings).HasForeignKey(r => r.RecipeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
