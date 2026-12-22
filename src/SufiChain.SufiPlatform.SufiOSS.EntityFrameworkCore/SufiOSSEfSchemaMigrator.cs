using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore;
using SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;
using SufiChain.SufiPlatform.Editions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Features.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Localization.EntityFrameworkCore;
using SufiChain.SufiPlatform.Menus.EntityFrameworkCore;
using SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.Permissions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Settings.EntityFrameworkCore;
using SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tags.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tenants.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiOSS;

/// <summary>
/// Creates the OSS EF schema before seed.
/// Contexts that ship migrations use <see cref="DatabaseFacade.MigrateAsync"/>.
/// Contexts without a migration use the relational creator so a second context
/// can add its tables to a database the first context already created.
/// </summary>
public static class SufiOSSEfSchemaMigrator
{
    public static async Task MigrateAsync(SufiOSSSetupDocument? setup, CancellationToken cancellationToken = default)
    {
        if (setup is null ||
            string.Equals(setup.Persistence, SufiOSSPersistenceKinds.Mongo, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await MigrateContextAsync(new SufiIdentityDbContext(Options<SufiIdentityDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new LocalizationDbContext(Options<LocalizationDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new TenantsDbContext(Options<TenantsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SettingsDbContext(Options<SettingsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new FeaturesDbContext(Options<FeaturesDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new PermissionsDbContext(Options<PermissionsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiComDbContext(Options<SufiComDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new OpenIddictDbContext(Options<OpenIddictDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new EditionsDbContext(Options<EditionsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new MenusDbContext(Options<MenusDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new TagsDbContext(Options<TagsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiBlobDatabaseDbContext(Options<SufiBlobDatabaseDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new HelpDeskDbContext(Options<HelpDeskDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiOSSKnowledgeBaseDbContext(Options<SufiOSSKnowledgeBaseDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new FormsDbContext(Options<FormsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new CMSDbContext(Options<CMSDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new FileManagerDbContext(Options<FileManagerDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiFinanceDbContext(Options<SufiFinanceDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiFinancePaymentsDbContext(Options<SufiFinancePaymentsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiFinanceWalletsDbContext(Options<SufiFinanceWalletsDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiFinanceInvoicingDbContext(Options<SufiFinanceInvoicingDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new SufiFinanceExchangeRatesDbContext(Options<SufiFinanceExchangeRatesDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new CrmDbContext(Options<CrmDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new CalendarDbContext(Options<CalendarDbContext>(setup)), cancellationToken);
        await MigrateContextAsync(new ShortLinksDbContext(Options<ShortLinksDbContext>(setup)), cancellationToken);
    }

    private static DbContextOptions<TContext> Options<TContext>(SufiOSSSetupDocument setup)
        where TContext : DbContext
    {
        var builder = new DbContextOptionsBuilder<TContext>();
        SufiOSSEntityFrameworkCoreModule.ApplyProvider(builder, setup);
        return builder.Options;
    }

    private static async Task MigrateContextAsync(DbContext context, CancellationToken cancellationToken)
    {
        await using (context)
        {
            if (context.Database.GetMigrations().Any())
            {
                await context.Database.MigrateAsync(cancellationToken);
                return;
            }

            var creator = context.GetService<IRelationalDatabaseCreator>();
            if (!await creator.ExistsAsync(cancellationToken))
            {
                await creator.CreateAsync(cancellationToken);
            }

            try
            {
                await creator.CreateTablesAsync(cancellationToken);
            }
            catch (Exception exception) when (AlreadyExists(exception))
            {
                await CreateMissingTablesAsync(context, cancellationToken);
            }
        }
    }

    private static async Task CreateMissingTablesAsync(DbContext context, CancellationToken cancellationToken)
    {
        var script = context.Database.GenerateCreateScript();
        foreach (var statement in SplitSql(script))
        {
            try
            {
                await context.Database.ExecuteSqlRawAsync(statement, cancellationToken);
            }
            catch (Exception exception) when (AlreadyExists(exception))
            {
            }
        }
    }

    private static IEnumerable<string> SplitSql(string script)
    {
        return script
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(statement => statement.Length > 0);
    }

    private static bool AlreadyExists(Exception exception)
    {
        var message = exception.ToString();
        return message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
            || message.Contains("There is already an object named", StringComparison.OrdinalIgnoreCase);
    }
}
