using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ITicketCommentAppService), typeof(TicketCommentAppService), typeof(SufiOssTicketCommentAppService))]
public class SufiOssTicketCommentAppService : TicketCommentAppService
{
    private readonly ITicketWorkflowRepository _workflows;

    public SufiOssTicketCommentAppService(
        ITicketRepository ticketRepository,
        TicketManager ticketManager,
        ITicketAutomationOrchestrator orchestrator,
        IUnitOfWorkManager unitOfWorkManager,
        IFileStorageIntegrationService fileStorageIntegrationService,
        ITicketWorkflowRepository workflows)
        : base(ticketRepository, ticketManager, orchestrator, unitOfWorkManager, fileStorageIntegrationService)
    {
        _workflows = workflows;
    }

    protected override async Task<Ticket> GetAccessibleTicketAsync(Guid ticketId)
    {
        var ticket = await base.GetAccessibleTicketAsync(ticketId);
        if (ticket.TryGetBoundStatus() != null)
        {
            return ticket;
        }

        var workflow = await _workflows.FindByStatusIdAsync(ticket.WorkflowStatusId);
        if (workflow != null)
        {
            ticket.Bind(workflow);
        }

        return ticket;
    }
}
