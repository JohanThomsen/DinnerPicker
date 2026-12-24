# DinnerPicker

A website for picking dinner. It gathers about 3800 dinner recipes from HelloFresh and Valdemarsro, mostly Danish, in
one place. Search them by dish or ingredient, and open the one you like on the site it comes from.

- Search that knows Danish word endings and looks through the ingredients too
- Pick dinner by swiping, alone or with others through a link (the groundwork is in, the pages are being built)
- A profile with your picked recipes: every dinner chosen in a pick you took part in while logged in
- Accounts with email and password, two-factor login, and Google sign-in when you configure it
- A heart on each recipe keeps it under Favourites in your profile
- The database is ready for ratings; the pages for them are not built yet
- Runs as two containers behind nginx

**Stack:** C# on .NET 10 (LTS), ASP.NET Core Razor Pages with ASP.NET Core Identity, Entity Framework Core on
PostgreSQL 17.

The recipes themselves are not in this repo. Without your own `recipes-dinner.jsonl` the site runs, but its list is
empty.

## Set up

You need Docker and the .NET SDK, 10.0.405 or a later 10.0.4xx (`global.json` pins it). Without a system-wide one,
install it in your home folder, from the repo root:

```sh
curl -fsSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
bash dotnet-install.sh --jsonfile global.json --install-dir ~/.dotnet
```

and put it on the path in every shell:

```sh
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
```

Then:

```sh
docker compose up -d --wait db    # PostgreSQL on localhost:5432
dotnet tool restore               # dotnet-ef, pinned in .config/dotnet-tools.json
dotnet ef database update --project src/DinnerPicker.Data --startup-project src/DinnerPicker.Web
dotnet run --project src/DinnerPicker.Web
```

The site is on http://localhost:5020, its health check on `/healthz`. The database password in `docker-compose.yml`
and `appsettings.Development.json` is for development only. The first `database update` logs a failed query on
`__EFMigrationsHistory`: that is EF Core looking for a table that is not there yet.

`docker compose down` stops the database, and `docker compose down -v` also deletes its data.

## Importing the recipes

The recipes come from a file outside this repo, `recipes-dinner.jsonl` (one JSON record per line). With the database up
and migrated:

```sh
dotnet run --project src/DinnerPicker.Importer -- <path to recipes-dinner.jsonl> --dry-run    # only says what it would do
dotnet run --project src/DinnerPicker.Importer -- <path to recipes-dinner.jsonl>
```

Run it again whenever the file changes. It finds each recipe by `(source, source_id)`, updates the ones that differ and
keeps their ids, so favourites and ratings stay. Recipes that are no longer in the file are left in the database.

It saves 250 recipes per transaction, shows progress on stderr and ends with the counts and the first ten failures. A
bad record does not stop the others. The exit code is 0 when everything was imported, 1 when something failed and 2 when
it could not start.

A dry run checks every record but saves none, so it cannot see the rare one that only PostgreSQL would refuse, such as
a text with a NUL character.

`dotnet run` uses the development database. Anywhere else, set `ConnectionStrings__Default`.

## Deploy

[deploy/README.md](deploy/README.md) takes a fresh Debian or Ubuntu server to a running site with https, and covers
updates, backups and what to do when it does not come up.

## Work on it

```sh
dotnet build    # warnings are errors
dotnet test     # starts its own PostgreSQL container, so Docker must be running
```

After changing an entity, add a migration:

```sh
dotnet ef migrations add <Name> --project src/DinnerPicker.Data --startup-project src/DinnerPicker.Web
```

EF Core, Npgsql and ASP.NET Core packages stay on 10.x. A plain `dotnet add package` picks 11.x, which needs .NET 11, so
pass `--version`. A new SDK version goes in both `global.json` and `Dockerfile`.

## Configuration

| Setting | What |
| --- | --- |
| `ConnectionStrings:Default` | The database. Required |
| `Database:MigrateOnStartup` | Apply pending migrations when the site starts. Off by default, on in production |
| `Authentication:Google:ClientId`, `:ClientSecret` | Google sign-in, off until set, see [Accounts](#accounts) |
| `DataProtection:KeysPath`, `ForwardedHeaders:TrustedNetwork` | Production only, see [deploy/README.md](deploy/README.md) |

As environment variables, write `:` as `__`.

## Accounts

People sign up with email and password. The pages are in `src/DinnerPicker.Web/Areas/Identity/Pages`; the ones not there
(change password, two-factor login, your data) come from ASP.NET Core Identity's own UI package. Five wrong passwords
lock an account for five minutes.

**Google sign-in.** The "Continue with Google" button shows once it is configured. Set both settings or
neither: with only the client ID, pages fail with "ClientSecret is missing".

1. In the [Google Cloud console](https://console.cloud.google.com/apis/credentials), set up the consent screen, then
   create an OAuth client ID of type "Web application".
2. Add the authorized redirect URI: the site's address plus `/signin-google`, such as
   `https://<your domain>/signin-google`, and `http://localhost:5020/signin-google` for development.
3. Set `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` to what Google gives you, and restart
   the site. In production use environment variables. In development keep them out of the repo:

   ```sh
   export Authentication__Google__ClientId=... Authentication__Google__ClientSecret=...
   ```

Google sign-in never attaches itself to an existing password account with the same email. The owner logs in with the
password and adds Google by clicking their email at the top, then Account.

**Email confirmation** is off, since nothing sends email yet, and so there is no "Forgot your password?" either: its
page and the ones that resend the confirmation or change the email answer 404. To turn all of it on, in `Program.cs`:

1. Register something that sends email: an implementation of
   `Microsoft.AspNetCore.Identity.UI.Services.IEmailSender`. Without it, Identity shows the confirmation link on the
   page to anyone.
2. Set `options.SignIn.RequireConfirmedAccount = true` in `AddDefaultIdentity`. Accounts made before that are
   unconfirmed, and must confirm before they can log in again.

## Picking dinner

Someone chooses food types to include or exclude and how many recipes to see (10 to 50, 25 unless they say otherwise),
and starts a **pick session**: that many random dinners that pass. Everyone who opens its link, `/pick/{code}`, swipes
through the same recipes in the same order, logged in or as a guest. `/pick/{code}/results` shows what each person
liked, and the one who started it makes the final selection.

- `src/DinnerPicker.Data/Picking`: `PickSessionService` does everything the pages need, and says in its comments when
  it returns null. It lives beside the data because it needs nothing of the web. `FoodTypes` has the food types and
  the Danish words that mark them. "Include" wants the food itself; "exclude" and "vegetarian" also mind the stocks and
  sauces in the word lists, so a dish with fish sauce does not count as fish but is left out when fish is excluded. It
  goes by the ingredients the source lists, so it is not an allergy check.
- `src/DinnerPicker.Web/Picking`: `PickIdentity.Current(HttpContext)` says who the visitor is, by account or by a guest
  cookie. A guest who logs in halfway is someone new in the session, and no longer its creator.
- `GET /pick/count?include=rice&include=pasta&exclude=fish` answers `{ "count": 42 }`, how many recipes pass. The start
  page shows it as the filter changes, and refuses to start with fewer than the chosen number. `PickSessionService.CreateAsync` itself
  does not refuse: it then takes all that pass.
- `POST /pick/{code}/swipes` with `{ "recipeId": 1, "liked": true }` answers 204 when saved, 400 for a recipe that is
  not in the session, 403 for someone who has not joined and 404 for an unknown session.
- Every swipe is also kept in `swipe_events`, and `PickSessionService.SwipeStatsAsync` sums them up per recipe. The
  recipe list and the results show it as "Liked 12 of 20 swipes overall", over all sessions, once a recipe has
  been swiped.
- `GET /pick/{code}/results.json` says who has swiped how far and liked what, for participants only (403 for others).
  The results page asks every 10 seconds, until everyone is done and dinner is chosen, and redraws when it changed.
- `ChooseAsync` also keeps the dinner in `picked_recipes` for every logged-in participant, not only the one who chose.
  They find it on `/profile/picked`, "Picked recipes" (`Pages/Profile`). A changed choice stays there, dimmed, with the
  dinner that stands now. Guests have no profile, so nothing is kept for them, and neither is it for someone who joins, or
  logs in and joins again, after dinner was chosen.
- A new visitor joins by giving a name. The results page has its own form for those whose first page it is.
- Ask people for a display name. A user name is their email, which the others in the session should not see.
  `PickSessionService.LastNameAsync` has the one they used last, to fill it in for them.

All three pages are built. Who built what:

| Task | Owns |
| --- | --- |
| DP-9 | `Pages/Pick/Index.*`: the filter and the start |
| DP-10 | `Pages/Pick/Session.*` and `wwwroot/js/pick-swipe.js`: the swipe cards |
| DP-11 | `Pages/Pick/Results.*` and the share and join flow |
| DP-13 | The number of recipes on the start page, `PickSessionService.RecipeCounts` |

`wwwroot/css/pick.css` has a section for each page. How the site looks, and the shared classes for it, is in
[docs/design/night-mode-app](docs/design/night-mode-app/IMPLEMENTATION.md). None changes the signatures in
`PickSessionService` without saying so.

## Favourites

Logged-in people press the heart on a recipe, in the recipe list or in the results of a pick, and find it again at
`/profile/favourites`. Guests see no heart. It is `Pages/Shared/_Favourite.cshtml`, a plain form
that `wwwroot/js/favourites.js` sends without loading the page again.

`POST /favourites/{recipeId}` takes that form, with its anti-forgery token. `favourite=true` or `false` says what it
should become; without it the favourite toggles. Asked for JSON (`Accept: application/json`) it answers
`{ "favourite": true }`, or 401 for a guest; otherwise it redirects to `returnUrl`. 400 without a valid token, 404 for an
unknown recipe.

## Layout

| Path | What |
| --- | --- |
| `src/DinnerPicker.Data` | Entities, `DinnerPickerDbContext`, migrations. Schema: [docs/schema.md](docs/schema.md) |
| `src/DinnerPicker.Web` | The site |
| `src/DinnerPicker.Importer` | Console importer for the recipe set |
| `tests/DinnerPicker.Tests` | xunit tests |
| `deploy/` | Deployment notes and nginx configuration |
| `docker-compose.yml` | PostgreSQL for development |
| `Dockerfile`, `docker-compose.prod.yml` | The image with the site and the importer, and the production stack |

## Licence

[MIT](LICENSE). That covers the code only: the recipes are not part of this repo and belong to the sites they come from.
The libraries in `src/DinnerPicker.Web/wwwroot/lib` and the font in `wwwroot/fonts` have their own licences beside them, and
`wwwroot/img/CREDITS.md` says where the photos are from.
