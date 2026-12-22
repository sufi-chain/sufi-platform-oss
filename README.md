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
- `SufiChain.SufiPlatform.SufiOSS.Setup.Engine`
- `SufiChain.SufiPlatform.SufiOSS.Setup.Cli`
- `SufiChain.SufiPlatform.SufiOSS.Setup.Gui`

v0.1.0 production modules are Calendar, CMS, Com, CRM, File Manager, Finance, Forms, HelpDesk, Short Links, Tags, and Menus, plus the platform foundation the host needs. SufiAI and Hooshvare are experimental and are not part of this product. Current source still references SufiAI for HelpDesk article search; that composition is removed for v0.1.0. Module behavior is documented in the platform catalog: https://github.com/sufi-chain/sufi-platform/blob/dev/docs/modules/index.md

The Sufi Platform and SufiTheme packages are AGPL-3.0-only. SufiBlazor is MIT.

## Host-only

Sufi Open Source runs as a single organization on one host. Multi-tenancy is disabled (`AbpMultiTenancyOptions.IsEnabled` is false). Tenant management pages, tenant creation APIs, the tenant switcher, and multi-tenant self-registration are not part of this host.

Persistence packages may still create the framework tenant tables the database model expects. Nothing in this host exposes a way to create a tenant, switch into one, or onboard another organization. That onboarding is reserved for Sufi Cloud SaaS and custom Enterprise licenses at https://sufichain.com.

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

## Quick start

Windows desktop: run `setup/publish/win-x64/SufiOSS.Setup.exe`.

Linux desktop: run `setup/publish/linux-x64/SufiOSS.Setup`.

Linux VPS or SSH: run `setup/sufioss-setup.sh`.

Setup asks for a language (`en`, `fa`, `ar`, `es`), then display name, public URL, and database. SQLite is the default. The default path writes the setup file, runs the published migrator, and starts the published host on Kestrel. Redis and Qdrant stay off unless Docker mode is selected. The web app starts only after migration succeeds.

Default public URL on a PC is `http://localhost:8080`. On a VPS, set the public URL to the domain. Setup then binds ports 80 and 443 through a reverse proxy and requests TLS.

SufiBot create-server runs the same setup engine headlessly:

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

SQLite needs no extra database service. Use connection string `Data Source=/app/data/sufioss.db` (file lives in the setup data folder). The `host` profile waits for the migrator.

Default passwords in Compose match the setup suggestions (`Your3Strong2Password`). Change them before any real deployment.

## Images

CI publishes both images from `.github/workflows/images.yml` to GHCR and Docker Hub. A publish runs on manual dispatch or a tag. A push to `dev` does not publish images.

Override image tags locally if needed:

```bash
export OSS_WEB_IMAGE=ghcr.io/sufi-chain/sufi-platform-oss:latest
export OSS_MIGRATOR_IMAGE=ghcr.io/sufi-chain/sufi-platform-oss-migrator:latest
```
