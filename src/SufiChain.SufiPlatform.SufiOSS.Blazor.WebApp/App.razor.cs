using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.SufiOSS.Zones;

namespace SufiChain.SufiPlatform.SufiOSS;

public partial class App
{
    private IComponentRenderMode? PageRenderMode
    {
        get
        {
            var path = HttpContextAccessor.HttpContext?.Request.Path ?? default;
            if (PublicSsrPaths.Matches(path))
            {
                return null;
            }

            return RenderMode.InteractiveServer;
        }
    }
}
