using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class GatewayStaffAccess : ITransientDependency
{
    public const string SupervisorRoleName = "staff.supervisor";

    private readonly IHelpDeskProjectRepository _projects;
    private readonly IHelpDeskProjectAccessAppService _access;
    private readonly IIdentityRoleRepository _roles;
    private readonly GatewayUserImpersonator _impersonator;

    public GatewayStaffAccess(
        IHelpDeskProjectRepository projects,
        IHelpDeskProjectAccessAppService access,
        IIdentityRoleRepository roles,
        GatewayUserImpersonator impersonator)
    {
        _projects = projects;
        _access = access;
        _roles = roles;
        _impersonator = impersonator;
    }

    public async Task GrantSupervisorProjectsAsync(HttpContext context)
    {
        var adminId = await _impersonator.FindAdminUserIdAsync()
            ?? throw new InvalidOperationException("The local OSS admin user was not created.");
        var role = await _roles.FindByNormalizedNameAsync(SupervisorRoleName.ToUpperInvariant())
            ?? throw new InvalidOperationException("The Content moderator role is missing.");
        var projects = await _projects.GetListAsync();

        using var _ = await _impersonator.ChangeAsync(adminId, context);
        foreach (var project in projects)
        {
            try
            {
                await _access.GrantAsync(
                    project.Id,
                    new GrantHelpDeskProjectAccessInput
                    {
                        PrincipalKind = HelpDeskProjectAccessPrincipalKind.Role,
                        PrincipalId = role.Id
                    });
            }
            catch (Volo.Abp.BusinessException exception)
                when (exception.Code == HelpDeskErrorCodes.DuplicateProjectAccessGrant)
            {
            }
        }
    }
}
