using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiOSS.Import;

public interface ISufiOSSWorkspaceImportAppService : IApplicationService
{
    Task ImportAsync(byte[] zipContent);
}
