using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.BlobDatabase.MongoDB;
using SufiChain.SufiPlatform.Calendar.MongoDB;
using SufiChain.SufiPlatform.Editions.MongoDB;
using SufiChain.SufiPlatform.Features.MongoDB;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.HelpDesk.LiveChat;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.Identity.MongoDB;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.Menus.MongoDB;
using SufiChain.SufiPlatform.OpenIddict.MongoDB;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.Permissions.MongoDB;
using SufiChain.SufiPlatform.Settings.MongoDB;
using SufiChain.SufiPlatform.ShortLinks.MongoDB;
using SufiChain.SufiPlatform.SufiCMS.MongoDB;
using SufiChain.SufiPlatform.SufiCom.Chat;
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

namespace SufiChain.SufiPlatform.SufiOSS;

[DependsOn(
    typeof(SufiIdentityMongoDbModule),
    typeof(SufiLocalizationMongoDbModule),
    typeof(SufiTenantsMongoDbModule),
    typeof(SufiSettingsMongoDbModule),
    typeof(SufiFeaturesMongoDbModule),
    typeof(SufiPermissionsMongoDbModule),
    typeof(SufiOpenIddictMongoDbModule),
    typeof(SufiEditionsMongoDbModule),
    typeof(SufiComMongoDbModule),
    typeof(SufiComChatMongoDbModule),
    typeof(SufiMenusMongoDbModule),
    typeof(SufiTagsMongoDbModule),
    typeof(SufiBlobDatabaseMongoDbModule),
    typeof(HelpDeskMongoDbModule),
    typeof(HelpDeskKnowledgeBaseMongoDbModule),
    typeof(HelpDeskTicketingMongoDbModule),
    typeof(HelpDeskLiveChatMongoDbModule),
    typeof(SufiFormsMongoDbModule),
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
public class SufiOSSMongoDbModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var setup = SufiOSSSetupStore.Load();
        var connection = setup?.ConnectionString ?? "mongodb://localhost:27017/SufiPlatform";
        Configure<AbpMongoDbOptions>(options =>
        {
            // Connection strings stay in configuration; this documents the OSS Mongo composition.
        });
        context.Services.Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connection;
            options.ConnectionStrings["SufiLocalization"] = connection;
            options.ConnectionStrings["SufiHelpDesk"] = connection;
            options.ConnectionStrings["SufiHelpDeskKnowledgeBase"] = connection;
            options.ConnectionStrings["SufiComChat"] = connection;
            options.ConnectionStrings["SufiHelpDeskTicketing"] = connection;
            options.ConnectionStrings["SufiHelpDeskLiveChat"] = connection;
        });
    }
}
