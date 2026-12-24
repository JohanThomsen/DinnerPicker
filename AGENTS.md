# Notes for agents working on DinnerPicker

Read README.md first: SDK path, development database, migrations, import, tests.

- Use your own database for manual checks: `docker run postgres:17` on a free port, and point the app at it with `ConnectionStrings__Default`. Port 5432 is the shared development database that tests and other agents use.
- Page stylesheets go in `wwwroot/css` (for example `pick.css`); a .css file under `Pages/` is served empty in development.
- The launch profile pins port 5020, which another agent's site may hold: run beside it with `dotnet run --no-launch-profile --project src/DinnerPicker.Web -- --urls http://127.0.0.1:<free port>`.
- In a fresh worktree run `dotnet restore` before `dotnet ef`, which otherwise fails with NETSDK1004.
- The design mockups in `docs/design/*/mockup.html` are static pages: open them as file:// URLs; they fetch fonts and photos from the internet, and lazy-loaded photos stay blank in full-page screenshots unless scrolled into view first.
- Every recipe in the development data has an image address, but 124 HelloFresh ones end in / and give no picture: `RecipeListItem.ThumbnailOf` returns null for those. To see the stand-in often, set some images to null in your own copy of the database.
- Run `dotnet test` in the normal output folder: with `--artifacts-path` the five ImporterProgramTests fail, because they find the importer by its bin path.
- To check touch-only styles (`pointer: coarse`), herdr-browser's `set device` is not enough: turn on touch and focus emulation over its CDP address (`get cdp-url`), e.g. from a bun script.
- With `--no-launch-profile` also set `ASPNETCORE_ENVIRONMENT=Development`, or the environment is Production, static web assets are off, and every stylesheet and script comes back empty (Content-Length 0).
- HelloFresh's stored image address (`h_640,w_1200`) squeezes a 3:2 photo: go through `RecipeListItem.ThumbnailOf`, which asks by width only.
- There is no ffmpeg or ImageMagick on this machine, so herdr-browser's record fails; Python has Pillow for stills.
- To make a save slow for a screenshot, lock the table in your own database (`begin; lock table pick_swipes in access exclusive mode; select pg_sleep(5); commit`); to make it fail, use `herdr-browser set offline on`.
- To check pages with real recipes, copy the development database into your own container: `docker exec dinnerpicker-db-1 pg_dump -U dinnerpicker dinnerpicker | docker exec -i <yours> psql -q -U dinnerpicker dinnerpicker`.
- For a picture of a real browser tab without a window: run headless Firefox with `--marionette --remote-allow-system-access`, switch to the chrome context and take a screenshot; its profile must be under `~/snap/firefox/common`.
- To see whether the results page's 10-second refresh redrew something, keep the element in a window variable and check `isConnected`: a marker attribute changes the markup that pick-results.js compares.
