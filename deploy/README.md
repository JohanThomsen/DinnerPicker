# Deployment

The site and PostgreSQL run as containers (`docker-compose.prod.yml`). nginx runs on the host in front of them, not in
a container: certbot can then set up and renew the certificate by itself, and the server's port 80 and 443 stay free
for other sites.

## What is tested

The containers, the import command, nginx passing requests on, the backup (also as the crontab line's command), the
restore and the wrong-password case below were run on a development machine, with nginx in a container. Steps marked
**(untested)** need a real server and a domain, and follow the tools' own documentation.

## Set up a fresh Debian or Ubuntu server

You need a domain name that points at the server, ports 80 and 443 open, and about 2 GB of memory: the first build runs
the whole .NET SDK. For a smaller server, see [Build the image elsewhere](#build-the-image-elsewhere). Run everything as
a user with `sudo`.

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

   If the first command ends with an error, or the second says anything else, see
   [When it does not come up](#when-it-does-not-come-up).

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

## When it does not come up

```sh
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs web
```

When all is well, `ps` shows both `db` and `web` as `Up ... (healthy)`, the log says `Application started`, and
`/healthz` answers `Healthy`, which means that the site reaches its database. Otherwise:

- `web` is `Restarting` or `unhealthy`: the reason is in its log, most often a setting in `.env`. `password
  authentication failed` means `POSTGRES_PASSWORD` was changed after the database was created.
- `db` is not healthy: look at `logs db` instead.
- `web` is missing from `ps`: it waits for `db`, or stopped before it started. `ps -a` shows it too.
- Both are healthy but the domain does not answer: the problem is in nginx. Try `sudo nginx -t` and
  `/var/log/nginx/error.log`.

Two lines in the log are expected. On the very first start, a failed command on `__EFMigrationsHistory` is the site
looking for a table it is about to create. And `No XML encryptor configured` says that the keys that protect sign-in
cookies lie unencrypted on the `keys` volume, which is fine on one server where only root can read it.

## Build the image elsewhere

**(untested)** Instead of building on the server, build on a machine with more memory and the same processor type, and
go through a registry that both can reach:

```sh
docker build -t registry.example.com/dinnerpicker .    # on the other machine
docker push registry.example.com/dinnerpicker
```

```sh
docker pull registry.example.com/dinnerpicker          # on the server
docker tag registry.example.com/dinnerpicker dinnerpicker
docker compose -f docker-compose.prod.yml up -d --no-build --wait
```

`docker-compose.prod.yml` names its image `dinnerpicker`, so the tag is all it needs. Update the same way, in place of
`build --pull`.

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

To do it every night at 03:15, add this line with `crontab -e`. It assumes the code is in `~/dinnerpicker`, keeps the
dumps of the last 30 days in `~/dinnerpicker-backups`, and needs a user in the `docker` group. In a crontab, `%` must be
written `\%`. The command is tested, cron running it is **(untested)**.

```
15 3 * * * umask 077; mkdir -p ~/dinnerpicker-backups && cd ~/dinnerpicker && docker compose -f docker-compose.prod.yml exec -T db pg_dump -U dinnerpicker -Fc dinnerpicker > ~/dinnerpicker-backups/dinnerpicker-$(date +\%F).dump && find ~/dinnerpicker-backups -name '*.dump' -mtime +30 -delete
```

A backup on the same disk is lost together with the server. Copy the dumps to another machine, and `.env` with them.
For example, from cron on that machine **(untested)**:

```sh
rsync -a you@dinnerpicker.example.com:dinnerpicker-backups/ dinnerpicker-backups/
```

To go back to a dump, **replacing what is in the database now**:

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
