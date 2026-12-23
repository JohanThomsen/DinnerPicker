# DinnerPicker

A website for picking dinner recipes: browse and search about 3800 of them, make an account, save favourites and rate.

**Stack:** C# on .NET 10 (LTS), ASP.NET Core Razor Pages with ASP.NET Core Identity, Entity Framework Core on
PostgreSQL 17. Built with SDK 10.0.405.

## Set up

You need Docker and the .NET 10 SDK. Without a system-wide SDK, install one in your home folder:

```sh
curl -fsSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
bash dotnet-install.sh --channel 10.0 --install-dir ~/.dotnet
```

and put it on the path in every shell:

```sh
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
```

Then, from the repo root:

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
pass `--version`.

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
password and adds Google by clicking their email at the top.

**Email confirmation** is off, since nothing sends email yet, and so there is no "Forgot your password?" either. To turn
both on, in `Program.cs`:

1. Register something that sends email: an implementation of
   `Microsoft.AspNetCore.Identity.UI.Services.IEmailSender`. Without it, Identity shows the confirmation link on the
   page to anyone.
2. Set `options.SignIn.RequireConfirmedAccount = true` in `AddDefaultIdentity`. Accounts made before that are
   unconfirmed, and must confirm before they can log in again.

## Layout

| Path | What |
| --- | --- |
| `src/DinnerPicker.Data` | Entities, `DinnerPickerDbContext`, migrations. Schema: [docs/schema.md](docs/schema.md) |
| `src/DinnerPicker.Web` | The site |
| `src/DinnerPicker.Importer` | Console importer for the recipe set |
| `tests/DinnerPicker.Tests` | xunit tests |
| `deploy/` | Deployment notes and nginx configuration |
| `docker-compose.yml` | PostgreSQL for development |

## Coming next

Three tasks run in parallel. Each stays in its own files:

- **DP-2, importer:** `src/DinnerPicker.Importer`; new files only in `src/DinnerPicker.Data`.
- **DP-3, accounts:** `src/DinnerPicker.Web/Areas/Identity`, other account pages (favourites, ratings) and
  `Pages/Shared/_LoginPartial.cshtml`.
- **DP-4, landing page, recipes and deployment:** `Pages/Index.cshtml`, `Pages/Recipes/*`,
  `Pages/Shared/_Layout.cshtml` and `wwwroot/css` in `src/DinnerPicker.Web`; `deploy/`, `Dockerfile` and
  `docker-compose.prod.yml`.

`Program.cs` is meant to be complete. New tests go in new files.
