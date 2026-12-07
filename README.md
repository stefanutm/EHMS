# EHMS

**Hosting operations, in one workspace.**

EHMS (Eloquence Hosting Management System) is a cross-platform desktop workspace for organizing the day-to-day operations of a hosting provider. It brings customer records, orders, hosted services, billing, support, infrastructure and audit history into one Avalonia application.

[![Build and release](https://github.com/stefanutm/EHMS/actions/workflows/build-release.yml/badge.svg)](https://github.com/stefanutm/EHMS/actions/workflows/build-release.yml)
[![.NET 8](https://img.shields.io/badge/.NET-8-512BD4)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/UI-Avalonia-8B5CF6)](https://avaloniaui.net/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

## What it includes

- Overview dashboard for revenue, services, open tickets, invoices and recent orders.
- Workspaces for clients, orders, services, billing, support, products, infrastructure and audit events.
- Optional read-only connection to a MySQL `ehms` database, with sample workspace data when the database is unavailable.
- Local CSV exports and CSV/PDF attachments for records.
- Locally saved audit events and profile photo.
- Romanian and English plus German, Spanish, French, Italian, Portuguese, Polish, Turkish, Dutch, Ukrainian and Russian interface labels.
- Light and dark themes with saved preferences.
- Native desktop builds for Windows, Linux and macOS.

EHMS is a management interface. Proxmox provisioning and Active Directory integration are not implemented in this release.

## Download

Open [Releases](https://github.com/stefanutm/EHMS/releases/latest) and download the archive for your system:

| Platform | Package |
| --- | --- |
| Windows x64 | `EHMS-<version>-win-x64.zip` |
| Linux x64 | `EHMS-<version>-linux-x64.tar.gz` |
| macOS Intel | `EHMS-<version>-osx-x64.tar.gz` |
| macOS Apple Silicon | `EHMS-<version>-osx-arm64.tar.gz` |

These are self-contained builds. The .NET runtime does not need to be installed to run a release package. Extract the archive and launch `EHMS.exe` on Windows or `EHMS` on Linux/macOS. On macOS/Linux, mark the executable as runnable if your file manager did not preserve its executable bit.

## Build from source

Requirements: .NET 8 SDK.

```powershell
dotnet restore EHMS.csproj
dotnet run --project EHMS.csproj
```

Publish a standalone build for the current host:

```powershell
dotnet publish EHMS.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Replace `win-x64` with `linux-x64`, `osx-x64` or `osx-arm64` for the other release targets.

## Docker on Linux

The Docker image packages the Linux x64 desktop application. EHMS is not a web service: the container needs access to a Linux X11 display, and its `/ehms-data` volume stores preferences, audit events, attachments and profile data. Windows and macOS users should use the native release packages.

Build the image on a Linux host (the UID/GID arguments keep the mounted X11 authorization file and data volume accessible to the current user):

```sh
docker build --platform linux/amd64 \
  --build-arg APP_UID="$(id -u)" \
  --build-arg APP_GID="$(id -g)" \
  -t ehms:local .
```

Run the desktop interface through the host X11 server:

```sh
XAUTHORITY_FILE="${XAUTHORITY:-$HOME/.Xauthority}"
docker run --rm -it --platform linux/amd64 \
  -e DISPLAY="$DISPLAY" \
  -e XAUTHORITY=/tmp/.Xauthority \
  -v "$XAUTHORITY_FILE:/tmp/.Xauthority:ro" \
  -v /tmp/.X11-unix:/tmp/.X11-unix:rw \
  -v ehms-data:/ehms-data \
  -e EHMS_DB_CONNECTION \
  --add-host=host.docker.internal:host-gateway \
  ehms:local
```

When connecting to MySQL on the host, use `host.docker.internal` as the server name in `EHMS_DB_CONNECTION`. Keep credentials outside the image. Database access remains read-only; without a reachable database, the application uses sample data. X11 forwarding exposes the host display to the container, so run the image only in an environment where that access is acceptable.

## Database connection

EHMS reads its optional connection string from `%APPDATA%/EHMS/appsettings.json` on Windows, or the equivalent application data directory on Linux/macOS:

```json
{
  "ConnectionString": "Server=localhost;Port=3306;Database=ehms;User ID=ehms_reader;Password=change-me;Connection Timeout=3;Default Command Timeout=5;"
}
```

The account should have read-only database permissions. If the connection is unavailable, the application uses sample data. The application does not execute `db.sql` or modify the MySQL schema.

User preferences, local audit events, profile photo and attachments are stored in the user's application data directory under `EHMS`.

## Continuous integration and releases

GitHub Actions builds Windows x64, Linux x64, macOS Intel and macOS Apple Silicon packages on pushes to `master` and pull requests. A push to `master` also publishes a GitHub Release with the self-contained archives. GitHub Pages is not used because EHMS is a native desktop application rather than a website.

## License

EHMS is distributed under the MIT License. See [LICENSE](LICENSE).
