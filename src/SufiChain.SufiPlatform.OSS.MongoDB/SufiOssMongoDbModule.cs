using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.BlobDatabase.MongoDB;
using SufiChain.SufiPlatform.Calendar.MongoDB;
using SufiChain.SufiPlatform.Editions.MongoDB;
using SufiChain.SufiPlatform.Features.MongoDB;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.Identity.MongoDB;
using SufiChain.SufiPlatform.Menus.MongoDB;
using SufiChain.SufiPlatform.OpenIddict.MongoDB;
using SufiChain.SufiPlatform.OSS.Setup;
using SufiChain.SufiPlatform.Permissions.MongoDB;
using SufiChain.SufiPlatform.Settings.MongoDB;
using SufiChain.SufiPlatform.ShortLinks.MongoDB;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;
using SufiChain.SufiPlatform.SufiCMS.MongoDB;
using SufiChain.SufiPlatform.SufiCom.MongoDB;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiForms.MongoDB;
using SufiChain.SufiPlatform.Tags.MongoDB;
using SufiChain.SufiPlatform.Tenants.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.OSS;

[DependsOn(
    typeof(SufiIdentityMongoDbModule),
    typeof(SufiTenantsMongoDbModule),
    typeof(SufiSettingsMongoDbModule),
    typeof(SufiFeaturesMongoDbModule),
    typeof(SufiPermissionsMongoDbModule),
    typeof(SufiOpenIddictMongoDbModule),
    typeof(SufiEditionsMongoDbModule),
    typeof(SufiComMongoDbModule),
    typeof(SufiMenusMongoDbModule),
    typeof(SufiTagsMongoDbModule),
    typeof(SufiBlobDatabaseMongoDbModule),
    typeof(HelpDeskMongoDbModule),
    typeof(HelpDeskKnowledgeBaseMongoDbModule),
    typeof(SufiFormsMongoDbModule),
    typeof(SufiAIMongoDbModule),
    typeof(SufiAIHooshvareMongoDBModule),
    typeof(SufiCMSMongoDbModule),
    typeof(SufiFileManagerMongoDbModule),
    typeof(SufiFinanceMongoDBModule),
    typeof(SufiFinancePaymentsMongoDBModule),
    typeof(SufiFinanceWalletsMongoDBModule),
    typeof(SufiFinanceInvoicingMongoDBModule),
    typeof(SufiFinanceExchangeRatesMongoDBModule),
    typeof(SufiCRMMongoDbModule),
    typeof(SufiCRMContactsMongoDbModule),
    typeof(SufiCalendarMongoDbModule),
    typeof(SufiShortLinksMongoDbModule))]
public class SufiOssMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var setup = SufiOssSetupStore.Load();
        var connection = setup?.ConnectionString ?? "mongodb://localhost:27017/SufiOss";
        Configure<AbpMongoDbOptions>(options =>
        {
            // Connection strings stay in configuration; this documents the OSS Mongo composition.
        });
        context.Services.Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connection;
        });
    }
}
