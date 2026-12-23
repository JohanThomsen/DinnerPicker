using DinnerPicker.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DinnerPicker.Data.Configurations;

internal class RecipeConfiguration :
    IEntityTypeConfiguration<Recipe>,
    IEntityTypeConfiguration<RecipeIngredient>,
    IEntityTypeConfiguration<RecipeStep>,
    IEntityTypeConfiguration<RecipeVariant>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("recipes");
        builder.HasIndex(r => new { r.Source, r.SourceId }).IsUnique();

        builder.HasIndex(r => r.Categories).HasMethod("gin");
        builder.HasIndex(r => r.Keywords).HasMethod("gin");
        builder.HasIndex(r => r.Cuisine).HasMethod("gin");

        builder.Property(r => r.Nutrition).HasColumnType("jsonb");
        builder.Property(r => r.SourceRating).HasColumnType("jsonb");
        builder.Property(r => r.SchemaTimes).HasColumnType("jsonb");

        builder.Property(r => r.SearchVector).HasComputedColumnSql(
            $"""
            setweight(to_tsvector('{DinnerPickerDbContext.SearchConfig}', title), 'A') ||
            setweight(to_tsvector('{DinnerPickerDbContext.SearchConfig}', ingredients_text), 'B') ||
            setweight(to_tsvector('{DinnerPickerDbContext.SearchConfig}', search_text), 'C')
            """,
            stored: true);
        builder.HasIndex(r => r.SearchVector).HasMethod("gin");
    }

    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("recipe_ingredients");
        builder.HasKey(i => new { i.RecipeId, i.Position });
        builder.HasOne(i => i.Recipe).WithMany(r => r.Ingredients).HasForeignKey(i => i.RecipeId);
    }

    public void Configure(EntityTypeBuilder<RecipeStep> builder)
    {
        builder.ToTable("recipe_steps");
        builder.HasKey(s => new { s.RecipeId, s.Position });
        builder.HasOne(s => s.Recipe).WithMany(r => r.Steps).HasForeignKey(s => s.RecipeId);
    }

    public void Configure(EntityTypeBuilder<RecipeVariant> builder)
    {
        builder.ToTable("recipe_variants");
        builder.HasKey(v => new { v.RecipeId, v.Position });
        builder.HasOne(v => v.Recipe).WithMany(r => r.Variants).HasForeignKey(v => v.RecipeId);
    }
}
