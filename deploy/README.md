# Deployment

Production runs in Docker: the site and PostgreSQL as containers, nginx on the host terminating TLS. The nginx site
and the deployment steps go here; `Dockerfile` and `docker-compose.prod.yml` go in the repo root (task DP-4).

What the site reads from its environment in production:

| Variable | What |
| --- | --- |
| `ConnectionStrings__Default` | Npgsql connection string. Required. |
| `Database__MigrateOnStartup` | `true` in the production compose file: the site applies pending migrations before it starts answering. The database must be up first. |
| `ForwardedHeaders__TrustedNetwork` | The Docker network nginx's requests arrive from, as CIDR (`172.30.0.0/24`). Without it the site ignores `X-Forwarded-*` and believes it is on plain http. Give the compose network a fixed subnet and publish the port on `127.0.0.1` only. |
| `DataProtection__KeysPath` | Folder for the keys that protect sign-in cookies. Must be a volume the app's user can write to, or everyone is signed out on each deployment. |
| `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret` | Turn on Google sign-in. Optional. |
| `ASPNETCORE_URLS` | Where the site listens. Not needed in a container: Microsoft's `aspnet` image already listens on port 8080 on all addresses. |
| `DOTNET_hostBuilder__reloadConfigOnChange` | Set to `false` in a container. The site then doesn't watch its settings files, which otherwise stops it from starting on a host that has run out of inotify instances. |

nginx must send `X-Forwarded-For`, `X-Forwarded-Proto` and `Host`.
