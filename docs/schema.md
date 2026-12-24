# Database schema

PostgreSQL, defined by the entities in `src/DinnerPicker.Data` and the EF Core migrations. Names are snake_case.

## Tables

| Table | Key | Holds |
| --- | --- | --- |
| `recipes` | `id`; unique `(source, source_id)` | One row per record of the merged recipe set |
| `recipe_ingredients` | `(recipe_id, position)` | `group_name` (null when ungrouped), `text` |
| `recipe_steps` | `(recipe_id, position)` | `text` |
| `recipe_variants` | `(recipe_id, position)` | `source_id`, `title`, `url`, `lang`, `reason` |
| `favourites` | `(user_id, recipe_id)` | `created_at` |
| `ratings` | `(user_id, recipe_id)` | `stars` (checked 1 to 5), `created_at`, `updated_at` |
| `pick_sessions` | `id`; unique `code` | One round of picking dinner: `created_at`, `created_by_user_id` (null for a guest), `included_types`, `excluded_types`, `recipe_count` (how many were asked for, 25 by default), `chosen_recipe_id` (null until the final selection) |
| `pick_session_recipes` | `(session_id, position)`; unique `(session_id, recipe_id)` | The recipes drawn for it, in order |
| `pick_participants` | `id`; unique `(session_id, user_id)` and `(session_id, guest_token)` | `display_name`, `user_id` or `guest_token` (checked: exactly one), `is_creator`, `joined_at` |
| `pick_swipes` | `(participant_id, recipe_id)` | `liked`, `swiped_at` (of the latest answer) |
| `picked_recipes` | `(user_id, session_id, recipe_id)` | The dinners chosen in the sessions a user took part in: `picked_at`, `replaced_at` (null for the choice that stands) |
| `swipe_events` | `id`; index on `recipe_id` | Every swipe a recipe ever got: `recipe_id`, `session_id`, `participant_id`, `liked`, `swiped_at`. Rows are only added |
| `users`, `roles`, `user_roles`, `user_claims`, `user_logins`, `user_tokens`, `role_claims` | Identity's own | ASP.NET Core Identity; `user_logins` is where Google sign-ins land |

One view, `recipe_swipe_stats`, sums up `swipe_events` per recipe: `recipe_id`, `times_swiped`, `likes`, `passes`,
`last_swiped_at`. A recipe that was never swiped has no row.

Positions are 0-based. Those of a recipe's parts follow the record's list order. Ingredient positions run across groups.

## Record field to column

| Record field | Column |
| --- | --- |
| `id` | Not stored: it is always `source` + `:` + `source_id` |
| `source`, `slug`, `url`, `title`, `description`, `image`, `shelf_life`, `lang`, `kind`, `kind_reason`, `search_text` | Same name |
| `source_id` | `source_id` as text. Valdemarsro's are integers in the file, HelloFresh's are strings |
| `intro[]`, `categories[]`, `keywords[]`, `cuisine[]` | Same name, `text[]` |
| `published_at`, `modified_at`, `scraped_at` | Same name, `timestamptz` |
| `yield{}`, `total_time{}`, `work_time{}` | `yield_text`, `yield_amount`, `yield_unit`, `total_time_text`, `total_time_minutes`, `work_time_text`, `work_time_minutes` |
| `ingredients[]` | `recipe_ingredients` |
| `ingredients_flat[]` | `ingredients_text`, joined with newlines (no line contains one) |
| `instructions[]` | `recipe_steps` |
| `variants[]` | `recipe_variants` |
| `nutrition{}`, `schema_times{}` | Same name, `jsonb` |
| `rating{}` | `source_rating`, `jsonb` |

Times are stored as instants. The original UTC offset is dropped, and HelloFresh's `modified_at`, a bare date in the
file, becomes midnight UTC. Npgsql only accepts UTC values, so convert before saving.

## Why it looks like this

- **Surrogate key plus `(source, source_id)`.** Favourites and ratings point at `recipes.id`, so a new import must
  update the existing row it finds by `(source, source_id)`, never delete and insert.
- **Recipes that people saved cannot be deleted.** The foreign keys from `favourites` and `ratings` to `recipes`
  restrict, and so do those from the pick tables. Deleting a user does remove their favourites and ratings.
- **A pick session outlives the account that started it.** Deleting a user removes them as a participant, with their
  swipes, and empties `created_by_user_id`. The others keep the session, but nobody can choose any more: the creator is
  the participant with `is_creator`, which guests can be too.
- **`pick_swipes` is the answer, `swipe_events` the history.** The first has one row per participant and recipe, which a
  new swipe replaces. The second gets a row for every swipe the server receives, in the same statement. "Undo" on the
  swipe page only brings the card back, so it adds nothing itself: the swipe that follows does, and the undone one
  stays. A swipe that timed out but was saved counts twice when the person swipes it again. The migration copied in
  the answers that were there before it, one per participant and recipe.
- **`picked_recipes` is the history of `chosen_recipe_id`, per person.** Every logged-in participant gets a row when
  dinner is chosen, guests do not. Another choice sets `replaced_at` on the old rows and adds new ones, so each user has
  one row per session with `replaced_at` null. Choosing an earlier recipe again clears its `replaced_at` and moves
  `picked_at`. The key starts with `user_id`, so it is also the index for one user's list. Deleting a user removes their
  rows; a session or recipe that someone has picked cannot be deleted. The migration copied in the dinners chosen before
  it, dated by the session's `created_at`, because the time of the choice was not kept.
- **Swipe events outlive the session and its people.** Deleting those empties `session_id` or `participant_id` and
  leaves the row.
- **`recipe_swipe_stats` is a view, not counters on `recipes`.** It cannot drift from the events, a swipe does not
  rewrite a wide recipe row, and the importer, which overwrites every column of a recipe, cannot reset it. Ask for the
  recipes you show by id (`WHERE recipe_id = ANY (...)`), so that only their events are counted through the index.
- **`guest_token` is a secret.** It is the guest's cookie, and whoever has it is that guest.
- **Food types are ids in `text[]`, not a table.** The list and its word lists are code, `FoodTypes` in
  `src/DinnerPicker.Data/Picking`. An id that is stored must keep its meaning.
- **Keywords, categories and cuisine are `text[]`, not tag tables.** They are plain labels owned by the source: at most
  a dozen per recipe, replaced as a whole on import, with nothing else to say about a tag. A GIN index answers "has
  this keyword", and `unnest` lists them all. Tag tables would add three joins for no gain.
- **`nutrition`, `source_rating` and `schema_times` are `jsonb`.** Their keys vary per record and the values are text
  with units (`"473 kcal"`). They are for display.
- **`source_rating` is not `ratings`.** The first is the source site's score, the second is our users' stars.
- **Variants have no foreign key.** They are near-duplicates that were left out of the set, so there is no row to
  point at.

## Search

`recipes.search_vector` is a generated `tsvector` with a GIN index: `title` weighs A, `ingredients_text` B and
`search_text` C. A generated column cannot read another table, which is why the ingredient lines are also on the recipe
row; write both together.

It uses PostgreSQL's `danish` configuration for every row, because 93% of the recipes are Danish. Queries must use the
same one:

```csharp
db.Recipes.Where(r => r.SearchVector.Matches(
    EF.Functions.WebSearchToTsQuery(DinnerPickerDbContext.SearchConfig, text)))
```

Swedish and English recipes are still found, only with Danish word endings applied.
