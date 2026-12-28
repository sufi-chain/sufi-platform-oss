using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.OpenIddict;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.Tags;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiOSS;

/// <summary>
/// Pulls every composed module's Domain.Shared layer into the host so embedded
/// localization JSON and virtual file sets register before Blazor renders.
/// </summary>
[DependsOn(
    typeof(SufiFeaturesDomainSharedModule),
    typeof(SufiIdentityDomainSharedModule),
    typeof(SufiOpenIddictDomainSharedModule),
    typeof(SufiPermissionsDomainSharedModule),
    typeof(SufiSettingsDomainSharedModule),
    typeof(SufiLocalizationDomainSharedModule),
    typeof(SufiMenusDomainSharedModule),
    typeof(SufiTagsDomainSharedModule),
    typeof(HelpDeskDomainSharedModule),
    typeof(HelpDeskKnowledgeBaseDomainSharedModule),
    typeof(HelpDeskTicketingDomainSharedModule),
    typeof(HelpDeskLiveChatDomainSharedModule),
    typeof(SufiFormsDomainSharedModule),
    typeof(SufiComDomainSharedModule),
    typeof(SufiComChatDomainSharedModule),
    typeof(SufiCMSDomainSharedModule),
    typeof(SufiFileManagerDomainSharedModule),
    typeof(SufiFinanceDomainSharedModule),
    typeof(SufiFinancePaymentsDomainSharedModule),
    typeof(SufiFinanceWalletsDomainSharedModule),
    typeof(SufiFinanceInvoicingDomainSharedModule),
    typeof(SufiFinanceExchangeRatesDomainSharedModule),
    typeof(SufiCRMDomainSharedModule),
    typeof(SufiCRMContactsDomainSharedModule),
    typeof(SufiCalendarDomainSharedModule),
    typeof(SufiShortLinksDomainSharedModule))]
public class SufiOSSDomainSharedModule : AbpModule
{
}