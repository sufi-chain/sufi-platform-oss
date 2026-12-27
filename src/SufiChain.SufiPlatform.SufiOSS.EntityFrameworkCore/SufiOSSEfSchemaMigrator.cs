using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore;
using SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;
using SufiChain.SufiPlatform.Editions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Features.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Localization.EntityFrameworkCore;
using SufiChain.SufiPlatform.Menus.EntityFrameworkCore;
using SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.Permissions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Settings.EntityFrameworkCore;
using SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;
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

        await MigrateContextAsync(new SufiIdentityDbContext(Options<SufiIdentityDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new LocalizationDbContext(Options<LocalizationDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new TenantsDbContext(Options<TenantsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SettingsDbContext(Options<SettingsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new FeaturesDbContext(Options<FeaturesDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new PermissionsDbContext(Options<PermissionsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiComDbContext(Options<SufiComDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiComChatDbContext(Options<SufiComChatDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new OpenIddictDbContext(Options<OpenIddictDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new EditionsDbContext(Options<EditionsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new MenusDbContext(Options<MenusDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new TagsDbContext(Options<TagsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiBlobDatabaseDbContext(Options<SufiBlobDatabaseDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new HelpDeskDbContext(Options<HelpDeskDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiOSSKnowledgeBaseDbContext(Options<SufiOSSKnowledgeBaseDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new TicketingDbContext(Options<TicketingDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new LiveChatDbContext(Options<LiveChatDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new FormsDbContext(Options<FormsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new CMSDbContext(Options<CMSDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new FileManagerDbContext(Options<FileManagerDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiFinanceDbContext(Options<SufiFinanceDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiFinancePaymentsDbContext(Options<SufiFinancePaymentsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiFinanceWalletsDbContext(Options<SufiFinanceWalletsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiFinanceInvoicingDbContext(Options<SufiFinanceInvoicingDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new SufiFinanceExchangeRatesDbContext(Options<SufiFinanceExchangeRatesDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new CrmDbContext(Options<CrmDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new ContactsDbContext(Options<ContactsDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new CalendarDbContext(Options<CalendarDbContext>(setup)), setup, cancellationToken);
        await MigrateContextAsync(new ShortLinksDbContext(Options<ShortLinksDbContext>(setup)), setup, cancellationToken);
    }

    private static DbContextOptions<TContext> Options<TContext>(SufiOSSSetupDocument setup)
        where TContext : DbContext
    {
        var builder = new DbContextOptionsBuilder<TContext>();
        SufiOSSEntityFrameworkCoreModule.ApplyProvider(builder, setup);
        return builder.Options;
    }

    private static async Task MigrateContextAsync(
        DbContext context,
        SufiOSSSetupDocument setup,
        CancellationToken cancellationToken)
    {
        await using (context)
        {
            var sqlite = string.Equals(setup.EfProvider, SufiOSSEfProviders.Sqlite, StringComparison.OrdinalIgnoreCase);
            if (!sqlite && context.Database.GetMigrations().Any())
            {
                await context.Database.MigrateAsync(cancellationToken);
                return;
            }

            var creator = context.GetService<IRelationalDatabaseCreator>();
            if (!await creator.ExistsAsync(cancellationToken))
            {
                await creator.CreateAsync(cancellationToken);
            }

            // Packaged models still emit SQL Server types and bracket filters.
            // SQLite native install creates tables from a rewritten script.
            if (sqlite)
            {
                await CreateMissingTablesAsync(context, sqlite: true, cancellationToken);
                return;
            }

            try
            {
                await creator.CreateTablesAsync(cancellationToken);
            }
            catch (Exception exception) when (AlreadyExists(exception))
            {
                await CreateMissingTablesAsync(context, sqlite: false, cancellationToken);
            }
        }
    }

    private static async Task CreateMissingTablesAsync(
        DbContext context,
        bool sqlite,
        CancellationToken cancellationToken)
    {
        var script = context.Database.GenerateCreateScript();
        foreach (var statement in SplitSql(script))
        {
            var sql = sqlite ? SanitizeSqliteSql(statement) : statement;
            try
            {
                await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
            }
            catch (Exception exception) when (AlreadyExists(exception))
            {
            }
        }
    }

    public static string SanitizeSqliteSql(string sql)
    {
        var rewritten = Regex.Replace(sql, @"n?varchar\s*\(\s*max\s*\)", "TEXT", RegexOptions.IgnoreCase);
        rewritten = Regex.Replace(rewritten, @"n?varchar\s*\(\s*\d+\s*\)", "TEXT", RegexOptions.IgnoreCase);
        rewritten = Regex.Replace(rewritten, @"\[(?<name>[^\]]+)\]", "\"${name}\"");
        return rewritten;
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
