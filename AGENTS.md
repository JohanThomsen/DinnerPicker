# Notes for agents working on DinnerPicker

Read README.md first: SDK path, development database, migrations, import, tests.

- Use your own database for manual checks: `docker run postgres:17` on a free port, and point the app at it with `ConnectionStrings__Default`. Port 5432 is the shared development database that tests and other agents use.
- Page stylesheets go in `wwwroot/css` (for example `pick.css`); a .css file under `Pages/` is served empty in development.
