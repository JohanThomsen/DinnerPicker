# Deployment

The site and PostgreSQL run as containers (`docker-compose.prod.yml`). nginx runs on the host in front of them, not in
a container: certbot can then set up and renew the certificate by itself, and the server's port 80 and 443 stay free
for other sites.

## What is tested

The containers, the import command, nginx passing requests on, the backup and the restore were run on a development
machine, with nginx in a container. Steps marked **(untested)** need a real server and a domain, and follow the tools'
own documentation.

## Set up a fresh Debian or Ubuntu server

You need a domain name that points at the server, and ports 80 and 443 open. Run everything as a user with `sudo`.

1. **Install Docker, nginx, git and certbot (untested).**

   ```sh
   curl -fsSL https://get.docker.com | sudo sh
   sudo usermod -aG docker "$USER"    # log out and in again afterwards
   sudo apt install -y nginx git certbot python3-certbot-nginx
   ```

   Members of the `docker` group can do anything on the server. Use `sudo docker` instead if that is too much.

2. **Get the code (untested, the repository has no public address yet).**

   ```sh
   git clone <repository url> dinnerpicker
   cd dinnerpicker
   ```

   All commands below run in this folder.

3. **Write the settings.**

   ```sh
   cp deploy/env.example .env
   chmod 600 .env
   openssl rand -hex 24    # paste the result after POSTGRES_PASSWORD= in .env
   ```

4. **Build and start.** The site creates its tables when it starts.

   ```sh
   docker compose -f docker-compose.prod.yml up -d --build --wait
   curl http://127.0.0.1:5000/healthz    # Healthy
   ```

5. **Import the recipes.** Copy `recipes-dinner.jsonl` to the server first; it is not in the repository. The importer
   runs as an unprivileged user, so the file must be readable by everyone (`chmod 644`).

   ```sh
   docker compose -f docker-compose.prod.yml run --rm \
     -v /full/path/to/recipes-dinner.jsonl:/data/recipes-dinner.jsonl:ro \
     web dotnet DinnerPicker.Importer.dll /data/recipes-dinner.jsonl
   ```

6. **Put nginx in front (untested as an installed site).** Set your domain in `server_name` in the copy.

   ```sh
   sudo cp deploy/nginx/dinnerpicker.conf /etc/nginx/sites-available/
   sudo nano /etc/nginx/sites-available/dinnerpicker.conf
   sudo ln -s /etc/nginx/sites-available/dinnerpicker.conf /etc/nginx/sites-enabled/
   sudo nginx -t && sudo systemctl reload nginx
   ```

7. **Turn on https (untested).** Certbot edits the installed nginx file and renews the certificate on its own.

   ```sh
   sudo certbot --nginx -d dinnerpicker.example.com
   ```

Containers come back by themselves after a reboot.

## Update

```sh
git pull
docker compose -f docker-compose.prod.yml build --pull
docker compose -f docker-compose.prod.yml pull db    # PostgreSQL's own patches
docker compose -f docker-compose.prod.yml up -d --wait
```

New migrations run when the site starts, and the site is down for the few seconds that takes. Migrations are not undone
by going back to an older version, so make a backup first.

## Back up and restore

Dump the database instead of copying its volume, which is only safe while the database is stopped:

```sh
umask 077    # the dump holds emails and password hashes, so only you may read it
docker compose -f docker-compose.prod.yml exec -T db \
  pg_dump -U dinnerpicker -Fc dinnerpicker > dinnerpicker-$(date +%F).dump
```

Keep the file on another machine, together with `.env`. To go back to a dump, **replacing what is in the database now**:

```sh
docker compose -f docker-compose.prod.yml stop web
docker compose -f docker-compose.prod.yml exec -T db \
  pg_restore -U dinnerpicker -d dinnerpicker --clean --if-exists < dinnerpicker-2026-12-31.dump
docker compose -f docker-compose.prod.yml start web
```

The `keys` volume is not in the dump. Losing it only signs everyone out.

`docker compose -f docker-compose.prod.yml down` stops everything and keeps the data. With `-v` it **deletes the
database**.

## Settings

`.env` holds what differs between servers, `docker-compose.prod.yml` the rest.

| Variable | Set in | What |
| --- | --- | --- |
| `POSTGRES_PASSWORD` | `.env` | The database password. PostgreSQL only reads it when it creates the database |
| `ConnectionStrings__Default` | `.env` | Npgsql connection string. Takes the password from the line above |
| `Database__MigrateOnStartup` | `.env` | `true`: apply pending migrations before the site starts answering |
| `ASPNETCORE_ENVIRONMENT` | `.env` | `Production` |
| `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret` | `.env` | Turn on Google sign-in. Optional |
| `ForwardedHeaders__TrustedNetwork` | compose file | The Docker network that nginx's requests arrive from. Without it the site ignores `X-Forwarded-*` and believes it is on plain http. If the subnet is taken on your server, change it in this one place |
| `DataProtection__KeysPath` | compose file | Folder for the keys that protect sign-in cookies. On a volume, or everyone is signed out on each update |
| `DOTNET_hostBuilder__reloadConfigOnChange` | compose file | `false`: the site doesn't watch its settings files, which otherwise stops it from starting on a host that has run out of inotify instances |
| `Logging__LogLevel__Microsoft.EntityFrameworkCore` | compose file | `Warning`: keeps every query out of the log |
