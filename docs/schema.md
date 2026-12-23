# Database schema

PostgreSQL, defined by the entities in `src/DinnerPicker.Data` and one EF Core migration. Names are snake_case.

## Tables

| Table | Key | Holds |
| --- | --- | --- |
| `recipes` | `id`; unique `(source, source_id)` | One row per record of the merged recipe set |
| `recipe_ingredients` | `(recipe_id, position)` | `group_name` (null when ungrouped), `text` |
| `recipe_steps` | `(recipe_id, position)` | `text` |
| `recipe_variants` | `(recipe_id, position)` | `source_id`, `title`, `url`, `lang`, `reason` |
| `favourites` | `(user_id, recipe_id)` | `created_at` |
| `ratings` | `(user_id, recipe_id)` | `stars` (checked 1 to 5), `created_at`, `updated_at` |
| `users`, `roles`, `user_roles`, `user_claims`, `user_logins`, `user_tokens`, `role_claims` | Identity's own | ASP.NET Core Identity; `user_logins` is where Google sign-ins land |

Positions are 0-based and follow the record's list order. Ingredient positions run across groups.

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
  restrict. Deleting a user does remove their favourites and ratings.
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
