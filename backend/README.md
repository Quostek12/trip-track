# TripTrack backend in Docker

## Updating Aspire and .NET

AppHost uses Aspire 17.0.1 and requires the Aspire CLI on PATH. With the CLI
installed, update it using `aspire update --self`, then run `aspire update`
from `TripTrack.AppHost`. Build the solution after updating.

The APIs target .NET 10 LTS. Container builds use SDK 10.0.405 and runtime
10.0.16, including the December 2026 security fixes. Update these Dockerfile
tags when newer servicing releases arrive, then rebuild and restart the APIs.
Updating NuGet packages alone does not update the host's .NET runtime or
replace already-running containers.

Check installed host runtimes with `dotnet --list-runtimes`. On Arch/CachyOS,
install the versioned packages with
`sudo pacman -S --needed dotnet-sdk-10.0 aspnet-runtime-10.0`, then keep them
updated with `sudo pacman -Syu`. Confirm the .NET 10 runtime is at least 10.0.16.
The unversioned packages can move to a newer major version.

Run the dependency audit with

```sh
dotnet list ServiceManagement.sln package --vulnerable --include-transitive
```

Restore also audits transitive packages. A clean package audit covers known
NuGet advisories and does not replace application or container OS security review.

## Run with Aspire

Start AppHost to build and run all five backend APIs as Docker containers,
alongside PostgreSQL. Each API appears as a container in the Aspire dashboard
with its endpoints, status, and console logs. Docker must be running and its
Buildx plugin must be installed (`docker buildx version`). On Arch Linux,
install it with `sudo pacman -S docker-buildx`.

```sh
dotnet run --project TripTrack.AppHost
```

The frontends run through Bun after loading nvm and running `nvm use` in the
frontend directory, using its `.nvmrc`. Install that Node version once with
`nvm install` if needed. The launcher uses Fish's nvm plugin when installed.
For Bash nvm it uses `NVM_DIR` when set and otherwise
looks in `~/.nvm` and `${XDG_DATA_HOME:-~/.local/share}/nvm`.
API ports match the table below. Stop any
Compose stack using those ports before starting AppHost. Aspire injects database
connections and service addresses into the containers. The first startup builds
the images and can take several minutes.

## Backend HTTPS

Aspire now exposes HTTPS for every backend API using the local ASP.NET Core
development certificate. It injects the certificate into the containers at
runtime. No private key is copied into an image or committed to this repository.

| Service | HTTPS URL |
| --- | --- |
| Gateway | https://localhost:5010 |
| Auth | https://localhost:7010 |
| Resources | https://localhost:7011 |
| Workers | https://localhost:7012 |
| Trips | https://localhost:7013 |

Open [Gateway HTTPS Swagger](https://localhost:5010/swagger).
Its service definitions use the HTTPS API URLs. The gateway accepts CORS
requests from both `http://localhost:4200` and `https://localhost:4200`.

Trust the development certificate once per developer account.

```sh
dotnet dev-certs https --trust
```

On Linux, if OpenSSL trust is reported as partial, include the development
certificate trust directory when starting CLI clients or Aspire.

```sh
env SSL_CERT_DIR="$HOME/.aspnet/dev-certs/trust:/etc/ssl/certs" dotnet run --project TripTrack.AppHost
```

Restart your browser after installing trust. A browser using a separate
certificate store may require importing the public development certificate.
Use localhost for these URLs. Public deployment requires a certificate valid
and trusted for the deployed hostname.

This change adds TLS to the browser-facing backend connections. The existing
HTTP endpoints remain available for the current frontend proxy. Gateway-to-API
HTTP, inter-service gRPC, and database traffic retain their existing private
network configuration. Automatic HTTPS redirection is disabled in this
container setup to avoid redirecting those internal requests to browser URLs.
Frontend HTTPS is configured separately. The Aspire dashboard retains its
existing launch profile.

## HTTPS with Docker Compose

Prepare the development certificate files, then use the HTTPS override.

```sh
bash scripts/setup-https.sh
docker compose -f compose.yaml -f compose.https.yaml up --build -d
```

The script uses `~/.aspnet/triptrack-https`, with an owner-only directory.
Its certificate and private key files are readable by the non-root container
user through read-only Compose secret mounts. Keep this directory private.
Use the same two Compose files for subsequent `logs` and `down` commands.

## Run with Docker Compose

Run Docker Compose from the backend directory. Choose one command.

```sh
docker compose up --build -d auth                  # Auth and PostgreSQL
docker compose up --build -d trips workers         # Trips with worker lookups
docker compose up --build -d                       # All APIs and PostgreSQL
```

Open [Gateway Swagger](http://localhost:5000/swagger) or use the API's HTTP port with `/swagger`.

The fixed gRPC ports below apply to Compose. Aspire allocates gRPC host ports
dynamically.

| Service | Local HTTP port | Local gRPC port |
| --- | ---: | ---: |
| gateway | 5000 | |
| auth | 7000 | |
| resources | 7001 | 7101 |
| workers | 7002 | 7102 |
| trips | 7003 | 7103 |

Each API starts independently. Include the services needed by the endpoints you call.
Trips looks up Workers. Resources looks up Workers and Trips. Gateway forwards
requests to the running APIs. Compose starts PostgreSQL automatically for each
database-backed API, which migrates its own database at startup.

Use `docker compose logs -f trips` to follow one service. Run `docker compose down`
to stop the stack. PostgreSQL data stays in the named volume.

This setup uses development settings and publishes ports only on localhost.
The default credentials are for local testing only. To override them, export
`POSTGRES_PASSWORD` before initializing the volume and `JWT_SECRET` (at least
32 bytes) for both Auth and Gateway.
