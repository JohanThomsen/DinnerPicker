using DinnerPicker.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DinnerPicker.Data.Configurations;

// Foreign keys to recipes restrict, as for favourites: removing a recipe must not silently change a session.
internal class PickConfiguration :
    IEntityTypeConfiguration<PickSession>,
    IEntityTypeConfiguration<PickSessionRecipe>,
    IEntityTypeConfiguration<PickParticipant>,
    IEntityTypeConfiguration<PickSwipe>,
    IEntityTypeConfiguration<PickedRecipe>,
    IEntityTypeConfiguration<SwipeEvent>,
    IEntityTypeConfiguration<RecipeSwipeStats>
{
    public void Configure(EntityTypeBuilder<PickSession> builder)
    {
        builder.ToTable("pick_sessions");
        builder.Property(s => s.Code).HasMaxLength(PickSession.CodeLength);
        builder.HasIndex(s => s.Code).IsUnique();
        builder.Property(s => s.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(s => s.RecipeCount).HasDefaultValue(PickSession.DefaultRecipeCount);
        // The others keep their session when the account of the one who started it is deleted.
        builder.HasOne(s => s.CreatedByUser).WithMany().HasForeignKey(s => s.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(s => s.ChosenRecipe).WithMany().HasForeignKey(s => s.ChosenRecipeId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<PickSessionRecipe> builder)
    {
        builder.ToTable("pick_session_recipes");
        builder.HasKey(r => new { r.SessionId, r.Position });
        builder.HasIndex(r => new { r.SessionId, r.RecipeId }).IsUnique();
        builder.HasOne(r => r.Session).WithMany(s => s.Recipes).HasForeignKey(r => r.SessionId);
        builder.HasOne(r => r.Recipe).WithMany().HasForeignKey(r => r.RecipeId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<PickParticipant> builder)
    {
        builder.ToTable("pick_participants", t => t.HasCheckConstraint(
            "ck_pick_participants_user_or_guest", "num_nonnulls(user_id, guest_token) = 1"));
        builder.Property(p => p.DisplayName).HasMaxLength(PickParticipant.DisplayNameMaxLength);
        builder.Property(p => p.JoinedAt).HasDefaultValueSql("now()");
        builder.HasIndex(p => new { p.SessionId, p.UserId }).IsUnique();
        builder.HasIndex(p => new { p.SessionId, p.GuestToken }).IsUnique();
        builder.HasOne(p => p.Session).WithMany(s => s.Participants).HasForeignKey(p => p.SessionId);
        builder.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<PickSwipe> builder)
    {
        builder.ToTable("pick_swipes");
        builder.HasKey(s => new { s.ParticipantId, s.RecipeId });
        builder.HasOne(s => s.Participant).WithMany(p => p.Swipes).HasForeignKey(s => s.ParticipantId);
        builder.HasOne(s => s.Recipe).WithMany().HasForeignKey(s => s.RecipeId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<PickedRecipe> builder)
    {
        builder.ToTable("picked_recipes");
        // Starts with the user, so it is also the index for one user's list.
        builder.HasKey(p => new { p.UserId, p.SessionId, p.RecipeId });
        builder.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId);
        // Restrict: removing a session must not silently empty people's history.
        builder.HasOne(p => p.Session).WithMany().HasForeignKey(p => p.SessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Recipe).WithMany().HasForeignKey(p => p.RecipeId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<SwipeEvent> builder)
    {
        builder.ToTable("swipe_events");
        builder.HasOne(e => e.Recipe).WithMany().HasForeignKey(e => e.RecipeId).OnDelete(DeleteBehavior.Restrict);
        // The history outlives the session and the people in it.
        builder.HasOne(e => e.Session).WithMany().HasForeignKey(e => e.SessionId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Participant).WithMany().HasForeignKey(e => e.ParticipantId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<RecipeSwipeStats> builder)
    {
        // Created by hand in the AddSwipeEvents migration.
        builder.ToView("recipe_swipe_stats");
        builder.HasKey(s => s.RecipeId);
    }
}
