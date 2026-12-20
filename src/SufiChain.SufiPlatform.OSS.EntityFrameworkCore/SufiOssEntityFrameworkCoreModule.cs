using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore;
using SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;
using SufiChain.SufiPlatform.Editions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Features.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.Identity.EntityFrameworkCore;
using SufiChain.SufiPlatform.Menus.EntityFrameworkCore;
using SufiChain.SufiPlatform.OpenIddict.EntityFrameworkCore;
using SufiChain.SufiPlatform.OSS.Setup;
using SufiChain.SufiPlatform.Permissions.EntityFrameworkCore;
using SufiChain.SufiPlatform.Settings.EntityFrameworkCore;
using SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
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

namespace SufiChain.SufiPlatform.OSS;

[DependsOn(
    typeof(SufiIdentityEntityFrameworkCoreModule),
    typeof(SufiTenantsEntityFrameworkCoreModule),
    typeof(SufiSettingsEntityFrameworkCoreModule),
    typeof(SufiFeaturesEntityFrameworkCoreModule),
    typeof(SufiPermissionsEntityFrameworkCoreModule),
    typeof(SufiComEntityFrameworkCoreModule),
    typeof(SufiOpenIddictEntityFrameworkCoreModule),
    typeof(SufiEditionsEntityFrameworkCoreModule),
    typeof(SufiMenusEntityFrameworkCoreModule),
    typeof(SufiTagsEntityFrameworkCoreModule),
    typeof(SufiBlobDatabaseEntityFrameworkCoreModule),
    typeof(HelpDeskEntityFrameworkCoreModule),
    typeof(HelpDeskKnowledgeBaseEntityFrameworkCoreModule),
    typeof(SufiFormsEntityFrameworkCoreModule),
    typeof(SufiAIEntityFrameworkCoreModule),
    typeof(SufiAIHooshvareEntityFrameworkCoreModule),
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
public class SufiOssEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var setup = SufiOssSetupStore.Load();
        context.Services.AddTransient<ISufiPermissionsDbContext>(sp => sp.GetRequiredService<PermissionsDbContext>());
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(builder => ApplyProvider(builder.DbContextOptions, setup));
        });
    }

    public static void ApplyProvider(DbContextOptionsBuilder builder, SufiOssSetupDocument? setup)
    {
        var connection = setup?.ConnectionString
            ?? "Server=localhost;Database=SufiOss;Trusted_Connection=True;TrustServerCertificate=True";
        var provider = setup?.EfProvider ?? SufiOssEfProviders.SqlServer;
        switch (provider)
        {
            case SufiOssEfProviders.PostgreSql:
                builder.UseNpgsql(connection);
                break;
            case SufiOssEfProviders.MySql:
            case SufiOssEfProviders.MariaDB:
                builder.UseMySQL(connection);
                break;
            case SufiOssEfProviders.Sqlite:
                builder.UseSqlite(connection);
                break;
            default:
                builder.UseSqlServer(connection);
                break;
        }
    }
}
