# Sufi Platform Open Source

Self-hosted Sufi Open Source for one organization. Run it with Docker Compose, finish first-run setup in the browser, then start the database profile you chose.

The host is host-only. It does not create tenants, switch tenants, or offer multi-tenant onboarding. Multi-tenant onboarding is available through Sufi Cloud SaaS or custom Enterprise licenses at https://sufichain.com.

No license or registration needed. Free-tier limits apply only to the hosted Sufi Chain SaaS.

Published images:

- `ghcr.io/sufi-chain/sufi-platform-oss`
- `ghcr.io/sufi-chain/sufi-platform-oss-migrator`
- `sufichain/sufi-platform-oss`
- `sufichain/sufi-platform-oss-migrator`

Repository: https://github.com/sufi-chain/sufi-platform-oss

## Release line

This host tracks Sufi Platform `0.1.0-beta.14.2.0` and SufiTheme `0.1.0-beta.14.0.0` (`versions.props`). ABP packages are `10.6.1`. Open `SufiChain.SufiPlatform.OSS.slnx`.

The solution projects are:

- `SufiChain.SufiPlatform.OSS.Domain.Shared`
- `SufiChain.SufiPlatform.OSS.Application`
- `SufiChain.SufiPlatform.OSS.EntityFrameworkCore`
- `SufiChain.SufiPlatform.OSS.MongoDB`
- `SufiChain.SufiPlatform.OSS.DbMigrator`
- `SufiChain.SufiPlatform.OSS.Blazor.WebApp`
- `SufiChain.SufiPlatform.OSS.Blazor.WebApp.Client`
- `SufiChain.SufiPlatform.OSS.Setup`

The web app references the platform modules it hosts (account, identity, editions, help desk, forms, SufiCom, dashboard, branding, SufiAI for HelpDesk article search, CMS, File Manager, Finance, CRM, Calendar, Short Links, and the server authentication package) at `SufiVersion`. Module behavior is documented in the platform catalog: https://github.com/sufi-chain/sufi-platform/blob/dev/docs/modules/index.md

The Sufi Platform and SufiTheme packages are AGPL-3.0-only. SufiBlazor is MIT.

## Host-only

Sufi Open Source runs as a single organization on one host. Multi-tenancy is disabled (`AbpMultiTenancyOptions.IsEnabled` is false). Tenant management pages, tenant creation APIs, the tenant switcher, and multi-tenant self-registration are not part of this host.

Persistence packages may still create the framework tenant tables the database model expects. Nothing in this host exposes a way to create a tenant, switch into one, or onboard another organization. That onboarding is reserved for Sufi Cloud SaaS and custom Enterprise licenses at https://sufichain.com.

## Requirements

- Docker and Docker Compose

## Quick start

From the repository root:

```bash
cd etc/docker
docker compose up -d
```

Open http://localhost:8080. Redis, Qdrant, and the Open Source web app start immediately. **No database container starts until you choose an engine on the first-run page.**

On that page:

1. Set the public app URL (default `http://localhost:8080`).
2. Choose EF Core or MongoDB, then the provider if you use EF.
3. Accept or edit the suggested connection string.
4. Save. Setup writes under the `oss_data` volume (setup state only).

## Start the database and migrate

After the wizard has saved your choice, enable that engine's Compose profile and run migrations. Pick **one**:

```bash
docker compose --profile sqlserver --profile migrate up -d
docker compose --profile postgres --profile migrate up -d
docker compose --profile mysql --profile migrate up -d
docker compose --profile mariadb --profile migrate up -d
docker compose --profile mongo --profile migrate up -d
```

SQLite needs no extra database service. Use connection string `Data Source=/app/data/sufioss.db` (file lives on `oss_data`).

Default passwords in Compose match the wizard's suggested connection strings (`Your3Strong2Password`). Change them before any real deployment.

## Images

CI publishes both images from `.github/workflows/images.yml` to GHCR and Docker Hub. A publish runs on manual dispatch or a tag. A push to `dev` does not publish images.

Override image tags locally if needed:

```bash
export OSS_WEB_IMAGE=ghcr.io/sufi-chain/sufi-platform-oss:latest
export OSS_MIGRATOR_IMAGE=ghcr.io/sufi-chain/sufi-platform-oss-migrator:latest
```
