# Sufi Platform Open Source

Self-hosted Sufi Open Source for one organization. Run setup on the machine that will host the instance, then open the host.

The host is host-only. It does not create tenants, switch tenants, or offer multi-tenant onboarding. Multi-tenant onboarding is available through Sufi Cloud SaaS or custom Enterprise licenses at https://sufichain.com.

No license or registration needed. Free-tier limits apply only to the hosted Sufi Chain SaaS.

Published images:

- `ghcr.io/sufi-chain/sufi-platform-oss`
- `ghcr.io/sufi-chain/sufi-platform-oss-migrator`
- `sufichain/sufi-platform-oss`
- `sufichain/sufi-platform-oss-migrator`

Repository: https://github.com/sufi-chain/sufi-platform-oss

## Release line

This host tracks Sufi Platform `0.1.0-beta.15.0.0` and SufiTheme `0.1.0-beta.15.0.0` (`versions.props`). ABP packages are `10.6.1`. Open `SufiChain.SufiPlatform.SufiOSS.slnx`.

The solution projects are:

- `SufiChain.SufiPlatform.SufiOSS.Domain.Shared`
- `SufiChain.SufiPlatform.SufiOSS.Application`
- `SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore`
- `SufiChain.SufiPlatform.SufiOSS.MongoDB`
- `SufiChain.SufiPlatform.SufiOSS.DbMigrator`
- `SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp`
- `SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Client`
- `SufiChain.SufiPlatform.SufiOSS.Edge`
- `SufiChain.SufiPlatform.SufiOSS.Setup.Engine`
- `SufiChain.SufiPlatform.SufiOSS.Setup.Cli`
- `SufiChain.SufiPlatform.SufiOSS.Setup.Gui`

v0.1.0 production modules are Calendar, CMS, Com, CRM, File Manager, Finance, Forms, HelpDesk, Short Links, Tags, and Menus, plus the platform foundation the host needs. SufiAI and Hooshvare are experimental and are not part of this product. Current source still references SufiAI for HelpDesk article search; that composition is removed for v0.1.0. Module behavior is documented in the platform catalog: https://github.com/sufi-chain/sufi-platform/blob/dev/docs/modules/index.md

The Sufi Platform and SufiTheme packages are AGPL-3.0-only. SufiBlazor is MIT.

## Host-only

Sufi Open Source runs as a single organization on one host. Multi-tenancy is disabled (`AbpMultiTenancyOptions.IsEnabled` is false). Tenant management pages, tenant creation APIs, the tenant switcher, and multi-tenant self-registration are not part of this host.

This host does not compose tenant management, editions, or SaaS control-plane modules. Nothing here creates a tenant, switches into one, manages editions, or onboards another organization. That onboarding is reserved for Sufi Cloud SaaS and custom Enterprise licenses at https://sufichain.com.

## Requirements

v0.1.0 default install runs the published host on Kestrel with SQLite. Docker is not required for that path. Pass `--docker`, or choose Docker in setup, for Redis, Qdrant, and a database container.

## Publish setup

From the repository root:

```bash
dotnet publish setup/SufiChain.SufiPlatform.SufiOSS.Setup.Cli/SufiChain.SufiPlatform.SufiOSS.Setup.Cli.csproj -c Release -r win-x64 --self-contained -o setup/publish/win-x64
dotnet publish setup/SufiChain.SufiPlatform.SufiOSS.Setup.Gui/SufiChain.SufiPlatform.SufiOSS.Setup.Gui.csproj -c Release -r win-x64 --self-contained -o setup/publish/win-x64
dotnet publish setup/SufiChain.SufiPlatform.SufiOSS.Setup.Cli/SufiChain.SufiPlatform.SufiOSS.Setup.Cli.csproj -c Release -r linux-x64 --self-contained -o setup/publish/linux-x64
dotnet publish setup/SufiChain.SufiPlatform.SufiOSS.Setup.Gui/SufiChain.SufiPlatform.SufiOSS.Setup.Gui.csproj -c Release -r linux-x64 --self-contained -o setup/publish/linux-x64
dotnet publish src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj -c Release -r win-x64 --self-contained -o setup/publish/win-x64/host
dotnet publish src/SufiChain.SufiPlatform.SufiOSS.DbMigrator/SufiChain.SufiPlatform.SufiOSS.DbMigrator.csproj -c Release -r win-x64 --self-contained -o setup/publish/win-x64/migrator
dotnet publish src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj -c Release -r linux-x64 --self-contained -o setup/publish/linux-x64/host
dotnet publish src/SufiChain.SufiPlatform.SufiOSS.DbMigrator/SufiChain.SufiPlatform.SufiOSS.DbMigrator.csproj -c Release -r linux-x64 --self-contained -o setup/publish/linux-x64/migrator
```

## Native payloads for Sufi Run

Sufi Run ships a self-contained host and migrator. Publish one runtime identifier at a time:

```bash
setup/publish-native.sh win-x64
setup/publish-native.sh linux-x64
setup/publish-native.sh linux-arm64
```

On Windows:

```powershell
setup/publish-native.ps1 -Rid win-x64
```

Each publish writes `artifacts/native/<rid>/host`, `artifacts/native/<rid>/migrator`, `artifacts/native/<rid>/edge`, and `artifacts/native/<rid>/version.json`. The version comes from `SufiVersion` in `versions.props`. The host, migrator, and edge include the .NET runtime; the target machine does not need a separate .NET install.

## Local network HTTPS

Sufi Run can publish a local server as `https://{name}.local`. The edge process listens on 443 and 80, or 8443 and 8080 when those ports are taken. It routes by host name to the loopback SufiOSS process, answers mDNS for `.local` names, and issues leaf certificates from a local root CA that is constrained to `.local`. The public root certificate is available at `/sufi-run-ca.cer` on the HTTP port. Device setup is at `http://{lan-ip}/setup`, with a `.mobileconfig` profile for iPhone and a `.crt` file for Android and Windows. Trust that certificate on each device that should open the HTTPS name. The host stays bound to `127.0.0.1`; `App:SelfUrl` becomes the `.local` HTTPS address, and forwarded headers are accepted from loopback. Domain mode publishes `https://shop.example.com` behind the owner's Traefik or IIS proxy; the proxy must run on the same computer or use host networking, preserve the host, set the HTTPS scheme, support WebSockets, and block `/sufi-run-gateway` and `/swagger`. The host also serves a PWA manifest, icons, and a service worker that shows a retry page when the server is unreachable.

Pack a GitHub Release after all three runtime identifiers are published:

```bash
setup/pack-native-release.sh
```

The pack writes:

- `artifacts/release/sufioss-<version>-win-x64.zip`
- `artifacts/release/sufioss-<version>-linux-x64.zip`
- `artifacts/release/sufioss-<version>-linux-arm64.zip`
- `artifacts/release/sufioss-manifest.json`

Each zip contains `host/`, `migrator/`, `edge/`, and `version.json`. The manifest names the version, runtime identifier, file name, size, and SHA-256 of each zip. `.github/workflows/native-release.yml` publishes those assets on a tag or a manual dispatch. Sufi Run reads `https://api.github.com/repos/sufi-chain/sufi-platform-oss/releases/latest` and downloads the zip for the current computer.

## Quick start

Windows desktop: run `setup/publish/win-x64/SufiOSS.Setup.exe`.

Linux desktop: run `setup/publish/linux-x64/SufiOSS.Setup`.

Linux VPS or SSH: run `setup/sufioss-setup.sh`.

Setup asks for a language (`en`, `fa`, `ar`, `es`), then display name, public URL, and database. SQLite is the default. The default path writes the setup file, runs the published migrator, and starts the published host on Kestrel. Redis and Qdrant stay off unless Docker mode is selected. The web app starts only after migration succeeds.

Default public URL on a PC is `http://localhost:8080`. On a VPS, set the public URL to the domain. Setup then binds ports 80 and 443 through a reverse proxy and requests TLS.

Sufi Run create-server runs the same setup engine headlessly:

```bash
sufioss-setup --headless --name Shop --url http://localhost:8080 --db sqlite
```

## Start the database and migrate

Setup starts the chosen database. You can also enable the Compose profile yourself. Pick **one**:

```bash
cd etc/docker
docker compose --profile sqlserver --profile migrate --profile host up -d
docker compose --profile postgres --profile migrate --profile host up -d
docker compose --profile mysql --profile migrate --profile host up -d
docker compose --profile mariadb --profile migrate --profile host up -d
docker compose --profile mongo --profile migrate --profile host up -d
```

SQLite needs no extra database service. Use connection string `Data Source=/app/data/sufiplatform.db` (file lives in the setup data folder). The `host` profile waits for the migrator.

Default passwords in Compose match the setup suggestions (`Your3Strong2Password`). Change them before any real deployment.

## Database file and providers

The default SQLite file is `sufiplatform.db` in the setup data folder. An older `sufioss.db` is renamed to `sufiplatform.db` the next time the host or migrator loads `data/oss-setup.json`.

Suggested names for the other engines:

| Engine | Setup `--db` | Persistence | EfProvider | Suggested connection |
| --- | --- | --- | --- | --- |
| SQLite | `sqlite` | `ef` | `Sqlite` | `Data Source=<data>/sufiplatform.db;Default Timeout=30` |
| SQL Server | `sqlserver` | `ef` | `SqlServer` | `Server=sqlserver,1433;Database=SufiPlatform;User Id=sa;Password=...;TrustServerCertificate=True` |
| PostgreSQL | `postgres` | `ef` | `PostgreSql` | `Host=postgres;Port=5432;Database=SufiPlatform;Username=sufi;Password=...` |
| MySQL | `mysql` | `ef` | `MySql` | `Server=mysql;Port=3306;Database=SufiPlatform;User=sufi;Password=...` |
| MariaDB | `mariadb` | `ef` | `MariaDB` | `Server=mariadb;Port=3306;Database=SufiPlatform;User=sufi;Password=...` |
| MongoDB | `mongo` | `mongo` | omitted | `mongodb://mongo:27017/SufiPlatform` |

Setup writes those values into `data/oss-setup.json`. The host and migrator read that file. They do not read `appsettings.json` for the shop connection.

### Change the EF provider

Do this on a stopped host. Changing the provider does not copy shop records from the old database.

1. Stop the SufiOSS host and migrator.
2. Start the new database, or enable the matching Compose profile (`sqlserver`, `postgres`, `mysql`, or `mariadb`). SQLite needs no extra service.
3. Edit `data/oss-setup.json`:
   - keep `"Persistence": "ef"`
   - set `"EfProvider"` to `Sqlite`, `SqlServer`, `PostgreSql`, `MySql`, or `MariaDB`
   - set `"ConnectionString"` to the new engine
4. Run the published migrator against that same data folder. The migrator creates the schema for the new provider and seeds the admin user.
5. Start the host again.

You can also rerun setup:

```bash
sufioss-setup --headless --name Shop --url http://localhost:8080 --db postgres --connection "Host=127.0.0.1;Port=5432;Database=SufiPlatform;Username=sufi;Password=Your3Strong2Password"
```

Native setup without Docker needs `--connection` for every engine except SQLite. Docker setup can start the matching database container.

A Sufi Run create-server currently writes SQLite and `sufiplatform.db`. To use another EF provider for that local server, stop the server, edit that server's `data/oss-setup.json`, run the migrator, then open the server again.

### Switch to MongoDB

MongoDB is a different persistence kind, not an EF provider.

1. Stop the host and migrator.
2. Start MongoDB, or enable the Compose `mongo` profile.
3. Edit `data/oss-setup.json`:
   - set `"Persistence": "mongo"`
   - remove `EfProvider`, or leave it unused
   - set `"ConnectionString"` to a Mongo URL such as `mongodb://127.0.0.1:27017/SufiPlatform`
4. Run the migrator. It loads `SufiOSSMongoHostModule` and seeds the admin user. It does not run EF migrations.
5. Start the host. The host also loads `SufiOSSMongoHostModule` when `Persistence` is `mongo`.

Headless environment values for the same change are `SufiOSS__Persistence=mongo`, `SUFIOSS_PERSISTENCE=mongo`, or setup `--db mongo`.

Switching from SQLite or another EF database to MongoDB, or from MongoDB back to EF, starts a new store. Export anything you need first. There is no automatic record copy between EF and MongoDB.

## Images

CI publishes both images from `.github/workflows/images.yml` to GHCR and Docker Hub. A publish runs on manual dispatch or a tag. A push to `dev` does not publish images.

Override image tags locally if needed:

```bash
export OSS_WEB_IMAGE=ghcr.io/sufi-chain/sufi-platform-oss:latest
export OSS_MIGRATOR_IMAGE=ghcr.io/sufi-chain/sufi-platform-oss-migrator:latest
```
