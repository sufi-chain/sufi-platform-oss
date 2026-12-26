using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore;
using SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;
using SufiChain.SufiPlatform.Editions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Features.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.HelpDesk.LiveChat;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Localization.EntityFrameworkCore;
using SufiChain.SufiPlatform.Menus.EntityFrameworkCore;
using SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.Permissions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Settings.EntityFrameworkCore;
using SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tags.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tenants.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiOSS;

[DependsOn(
    typeof(SufiIdentityEntityFrameworkCoreModule),
    typeof(SufiLocalizationEntityFrameworkCoreModule),
    typeof(SufiTenantsEntityFrameworkCoreModule),
    typeof(SufiSettingsEntityFrameworkCoreModule),
    typeof(SufiFeaturesEntityFrameworkCoreModule),
    typeof(SufiPermissionsEntityFrameworkCoreModule),
    typeof(SufiComEntityFrameworkCoreModule),
    typeof(SufiComChatEntityFrameworkCoreModule),
    typeof(SufiOpenIddictEntityFrameworkCoreModule),
    typeof(SufiEditionsEntityFrameworkCoreModule),
    typeof(SufiMenusEntityFrameworkCoreModule),
    typeof(SufiTagsEntityFrameworkCoreModule),
    typeof(SufiBlobDatabaseEntityFrameworkCoreModule),
    typeof(HelpDeskEntityFrameworkCoreModule),
    typeof(HelpDeskKnowledgeBaseEntityFrameworkCoreModule),
    typeof(HelpDeskTicketingEntityFrameworkCoreModule),
    typeof(HelpDeskLiveChatEntityFrameworkCoreModule),
    typeof(SufiFormsEntityFrameworkCoreModule),
    typeof(SufiCMSEntityFrameworkCoreModule),
    typeof(SufiFileManagerEntityFrameworkCoreModule),
    typeof(SufiFinanceEntityFrameworkCoreModule),
    typeof(SufiFinancePaymentsEntityFrameworkCoreModule),
    typeof(SufiFinanceWalletsEntityFrameworkCoreModule),
    typeof(SufiFinanceInvoicingEntityFrameworkCoreModule),
    typeof(SufiFinanceExchangeRatesEntityFrameworkCoreModule),
    typeof(SufiCRMEntityFrameworkCoreModule),
    typeof(SufiCRMContactsEntityFrameworkCoreModule),
    typeof(SufiCalendarEntityFrameworkCoreModule),
    typeof(SufiShortLinksEntityFrameworkCoreModule))]
public class SufiOSSEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var setup = SufiOSSSetupStore.Load();
        context.Services.AddTransient<ISufiPermissionsDbContext>(sp => sp.GetRequiredService<PermissionsDbContext>());
        context.Services.AddTransient<ISufiLocalizationDbContext>(sp => sp.GetRequiredService<LocalizationDbContext>());
        context.Services.AddTransient<ISufiShortLinksDbContext>(sp => sp.GetRequiredService<ShortLinksDbContext>());
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(builder => ApplyProvider(builder.DbContextOptions, setup));
        });
        if (string.Equals(setup?.EfProvider, SufiOSSEfProviders.Sqlite, StringComparison.OrdinalIgnoreCase))
        {
            // Shared-file module DbContexts cannot each open a SQLite write
            // transaction. Keep units of work non-transactional; SaveChanges
            // still commits each DbContext, and WAL plus busy_timeout serialize writers.
            Configure<AbpUnitOfWorkDefaultOptions>(options =>
            {
                options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled;
                options.IsolationLevel = IsolationLevel.ReadCommitted;
            });
            context.Services.TryAddSingleton<UnitOfWorkManager>();
            context.Services.Replace(ServiceDescriptor.Singleton<IUnitOfWorkManager>(sp =>
                new SufiOSSSqliteUnitOfWorkManager(sp.GetRequiredService<UnitOfWorkManager>())));
        }
        context.Services.AddAbpDbContext<SufiOSSKnowledgeBaseDbContext>();
        Configure<Volo.Abp.Data.AbpDbConnectionOptions>(options =>
        {
            var connection = WithSqliteBusyTimeout(setup?.ConnectionString
                ?? "Server=localhost;Database=SufiPlatform;Trusted_Connection=True;TrustServerCertificate=True");
            ApplySharedConnection(options, connection);
        });
    }

    public static void ApplySharedConnection(Volo.Abp.Data.AbpDbConnectionOptions options, string connection)
    {
        options.ConnectionStrings.Default = connection;
        foreach (var name in SharedConnectionNames)
        {
            options.ConnectionStrings[name] = connection;
        }
    }

    public static readonly string[] SharedConnectionNames =
    [
        "SufiIdentity",
        "SufiLocalization",
        "SufiTenants",
        "SufiSettings",
        "SufiFeatures",
        "SufiPermissions",
        "SufiCom",
        "SufiComChat",
        "SufiOpenIddict",
        "SufiEditions",
        "SufiMenus",
        "SufiTags",
        "SufiBlobDatabase",
        "SufiHelpDesk",
        "SufiHelpDeskKnowledgeBase",
        "SufiHelpDeskTicketing",
        "SufiHelpDeskLiveChat",
        "SufiForms",
        "SufiCMS",
        "SufiFileManager",
        "SufiFinance",
        "SufiFinancePayments",
        "SufiFinanceWallets",
        "SufiFinanceInvoicing",
        "SufiFinanceExchangeRates",
        "SufiCRM",
        "SufiCRMContacts",
        "SufiCalendar",
        "SufiShortLinks"
    ];

    public static void ApplyProvider(DbContextOptionsBuilder builder, SufiOSSSetupDocument? setup)
    {
        var connection = WithSqliteBusyTimeout(setup?.ConnectionString
            ?? "Server=localhost;Database=SufiPlatform;Trusted_Connection=True;TrustServerCertificate=True");
        var provider = setup?.EfProvider ?? SufiOSSEfProviders.SqlServer;
        switch (provider)
        {
            case SufiOSSEfProviders.PostgreSql:
                builder.UseNpgsql(connection);
                break;
            case SufiOSSEfProviders.MySql:
            case SufiOSSEfProviders.MariaDB:
                builder.UseMySQL(connection);
                break;
            case SufiOSSEfProviders.Sqlite:
                builder.UseSqlite(connection);
                builder.AddInterceptors(new SufiOSSSqliteBusyInterceptor());
                break;
            default:
                builder.UseSqlServer(connection);
                break;
        }
    }

    private static string WithSqliteBusyTimeout(string connection)
    {
        if (!connection.Contains("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            return connection;
        }

        var sqlite = connection.TrimEnd(';');
        if (!sqlite.Contains("Default Timeout=", StringComparison.OrdinalIgnoreCase))
        {
            sqlite += ";Default Timeout=30";
        }

        return sqlite;
    }
}
