using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using SufiChain.SufiPlatform.SufiOSS.Setup;

namespace SufiChain.SufiPlatform.SufiOSS.Hosting;

public static class SufiOSSRequestCulture
{
    public static string DefaultCulture =>
        SufiOSSCulture.Normalize(SufiOSSSetupStore.Load()?.Culture);

    public static void Apply(RequestLocalizationOptions options)
    {
        var cultures = SufiOSSCulture.Supported.Select(name => new CultureInfo(name)).ToList();
        options.DefaultRequestCulture = new RequestCulture(DefaultCulture);
        options.SupportedCultures = cultures;
        options.SupportedUICultures = cultures;
        options.RequestCultureProviders = options.RequestCultureProviders
            .Where(provider => provider is not AcceptLanguageHeaderRequestCultureProvider)
            .ToList();
    }
}
