# The same SDK as global.json: change both together, or the build stops with "compatible SDK not found".
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /repo

# Restore on its own layer, so a code change does not download the packages again.
COPY global.json Directory.Build.props ./
COPY src/DinnerPicker.Data/DinnerPicker.Data.csproj src/DinnerPicker.Data/
COPY src/DinnerPicker.Importer/DinnerPicker.Importer.csproj src/DinnerPicker.Importer/
COPY src/DinnerPicker.Web/DinnerPicker.Web.csproj src/DinnerPicker.Web/
RUN dotnet restore src/DinnerPicker.Importer && dotnet restore src/DinnerPicker.Web

# Both programs go in one folder. The site is published last, so its files win where the two overlap.
# The development settings stay out of the image; the importer's project needs the file to build.
COPY src/ src/
RUN dotnet publish src/DinnerPicker.Importer --no-restore -c Release -o /app \
    && dotnet publish src/DinnerPicker.Web --no-restore -c Release -o /app \
    && rm /app/appsettings.Development.json

# What the site runs on. The 10.0 tag picks up security patches on a rebuild with --pull.
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# curl is for the health check in docker-compose.prod.yml. /keys holds the sign-in cookie keys: a new volume mounted
# there takes over this folder's owner, which lets the site write to it.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && install -d -o "$APP_UID" -g "$APP_UID" -m 700 /keys

WORKDIR /app
COPY --from=build /app ./

# The base image's own unprivileged user. The base image also makes the site listen on 8080.
USER $APP_UID
EXPOSE 8080

# CMD and not ENTRYPOINT, so the importer can be run in its place:
# docker compose run web dotnet DinnerPicker.Importer.dll <file>
CMD ["dotnet", "DinnerPicker.Web.dll"]
