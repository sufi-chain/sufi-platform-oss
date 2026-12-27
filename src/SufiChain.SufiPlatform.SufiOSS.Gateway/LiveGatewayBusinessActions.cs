using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.FileManager.FileFolders;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class LiveGatewayBusinessActions : IGatewayBusinessActions, ITransientDependency
{
    private readonly IHelpDeskProjectAppService _projects;
    private readonly IFileItemAppService _files;
    private readonly IFolderAppService _folders;
    private readonly ITicketFileAppService _ticketFiles;
    private readonly ITicketCommentAppService _comments;
    private readonly IKBArticleAppService _articles;
    private readonly IKBSearchAppService _search;
    private readonly GatewayLedger _ledger;
    private readonly IConfiguration _configuration;
    private readonly IChatSessionAppService _chatSessions;
    private readonly IChatSessionRepository _chatSessionRepository;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public LiveGatewayBusinessActions(
        IHelpDeskProjectAppService projects,
        IFileItemAppService files,
        IFolderAppService folders,
        ITicketFileAppService ticketFiles,
        ITicketCommentAppService comments,
        IKBArticleAppService articles,
        IKBSearchAppService search,
        GatewayLedger ledger,
        IConfiguration configuration,
        IChatSessionAppService chatSessions,
        IChatSessionRepository chatSessionRepository,
        IAsyncQueryableExecuter asyncExecuter,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _projects = projects;
        _files = files;
        _folders = folders;
        _ticketFiles = ticketFiles;
        _comments = comments;
        _articles = articles;
        _search = search;
        _ledger = ledger;
        _configuration = configuration;
        _chatSessions = chatSessions;
        _chatSessionRepository = chatSessionRepository;
        _asyncExecuter = asyncExecuter;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task<SaveFileResult> SaveFileAsync(SaveFileRequest request, CancellationToken cancellationToken)
    {
        var project = await _projects.GetAsync(request.ProjectId);
        var bytes = await ReadBytesAsync(request, cancellationToken);
        var uploaded = await _files.UploadForIntegrationAsync(new UploadFileInput
        {
            FileName = request.FileName,
            Content = bytes,
            MimeType = request.MimeType,
            FolderPath = HelpDeskConsts.ArticleFolderForProject(project.Key),
            AutoConfirm = true,
            EntityType = "HelpDeskProject",
            EntityId = project.Id
        });
        return new SaveFileResult
        {
            FileId = uploaded.Id,
            FileName = uploaded.OriginalName,
            FolderId = uploaded.FolderId
        };
    }

    public Task DeleteFileAsync(Guid fileId, CancellationToken cancellationToken) => _files.DeleteAsync(fileId);

    public async Task<LinkFileResult> LinkFileAsync(LinkFileRequest request, CancellationToken cancellationToken)
    {
        if (request.CommentId is Guid commentId)
        {
            await _ticketFiles.AttachExistingAsync(new TicketFileAttachExistingInput
            {
                TicketId = request.TicketId,
                CommentId = commentId,
                FileId = request.FileId
            });
        }

        _ledger.RememberFileLink(request.FileId, request.TicketId);
        return new LinkFileResult { FileId = request.FileId, TicketId = request.TicketId };
    }

    public async Task<UnlinkFileResult> UnlinkFileAsync(UnlinkFileRequest request, CancellationToken cancellationToken)
    {
        var file = await _files.GetAsync(request.FileId);
        var content = await _files.GetDownloadContentAsync(request.FileId, token: null);
        if (content.Content is null)
        {
            throw new InvalidOperationException("The linked file could not be read.");
        }

        var folder = await _folders.GetOrCreateFolderByPathAsync("/Unlinked")
            ?? throw new InvalidOperationException("The Unlinked folder could not be created.");
        var moved = await _files.SaveAsAsync(request.FileId, new SaveAsFileInput
        {
            SourceId = request.FileId,
            FileName = file.OriginalName,
            Content = content.Content.Content,
            MimeType = file.MimeType,
            FolderId = folder.Id
        });
        await _files.DeleteAsync(request.FileId);
        _ledger.ForgetFileLink(request.FileId);
        return new UnlinkFileResult
        {
            FileId = moved.Id,
            FolderId = moved.FolderId,
            FolderPath = folder.Path
        };
    }

    public async Task<ListArticlesResult> ListArticlesAsync(ListArticlesRequest request, CancellationToken cancellationToken)
    {
        if (request.RequireVectorSearch && string.IsNullOrWhiteSpace(_configuration["VectorStore:Qdrant:Url"]))
        {
            return new ListArticlesResult
            {
                Unavailable = true,
                Reason = "Article search needs Qdrant, and that service is off."
            };
        }

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = await _search.SearchAsync(new KBSearchInput
            {
                ProjectId = request.ProjectId,
                Query = request.Query,
                PublicOnly = false,
                MaxResultCount = 50
            });
            return new ListArticlesResult
            {
                Items = search.Items.Select(item => new ArticleItem
                {
                    Id = item.ArticleId,
                    Title = item.Title,
                    Slug = item.Slug
                }).ToList()
            };
        }

        var list = await _articles.GetListAsync(new GetKBArticlesInput
        {
            ProjectId = request.ProjectId,
            MaxResultCount = 50
        });
        return new ListArticlesResult
        {
            Items = list.Items.Select(item => new ArticleItem
            {
                Id = item.Id,
                Title = item.Title,
                Slug = item.Slug
            }).ToList()
        };
    }

    public async Task<PrepareReplyResult> PrepareReplyAsync(PrepareReplyRequest request, CancellationToken cancellationToken)
    {
        await _comments.AddInternalNoteAsync(request.TicketId, new AddCommentInput
        {
            Body = request.Body,
            IsInternalNote = true
        });
        var draftId = _ledger.RememberPreparedReply(request.TicketId, request.Body);
        return new PrepareReplyResult
        {
            DraftId = draftId,
            TicketId = request.TicketId,
            Sent = false
        };
    }

    public async Task<int> CountPlatformChatSessionsAsync(CancellationToken cancellationToken)
    {
        using var uow = _unitOfWorkManager.Begin();
        var query = await _chatSessionRepository.GetQueryableAsync();
        var count = await _asyncExecuter.CountAsync(
            query.Where(session => session.ContactId != null),
            cancellationToken);
        await uow.CompleteAsync(cancellationToken);
        return count;
    }

    public async Task<ContactSessionResult> FindOrCreateContactSessionAsync(
        ContactSessionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ContactId == Guid.Empty)
        {
            throw new InvalidOperationException("A CRM contact id is required.");
        }

        using var uow = _unitOfWorkManager.Begin();
        var query = await _chatSessionRepository.GetQueryableAsync();
        var existing = await _asyncExecuter.FirstOrDefaultAsync(
            query.Where(session =>
                session.ContactId == request.ContactId &&
                session.Status == ChatSessionStatus.Open),
            cancellationToken);
        if (existing is not null)
        {
            await uow.CompleteAsync(cancellationToken);
            return new ContactSessionResult
            {
                SessionId = existing.Id,
                ContactId = request.ContactId,
                Created = false
            };
        }

        var created = await _chatSessions.CreateAsync(new CreateChatSessionInput
        {
            Title = string.IsNullOrWhiteSpace(request.Title)
                ? request.Channel
                : request.Title
        });
        var session = await _chatSessionRepository.GetAsync(created.Id, cancellationToken: cancellationToken);
        session.AssignContact(request.ContactId);
        await _chatSessionRepository.UpdateAsync(session, autoSave: true, cancellationToken: cancellationToken);
        await uow.CompleteAsync(cancellationToken);
        return new ContactSessionResult
        {
            SessionId = session.Id,
            ContactId = request.ContactId,
            Created = true
        };
    }

    private static async Task<byte[]> ReadBytesAsync(SaveFileRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.ContentBase64))
        {
            return Convert.FromBase64String(request.ContentBase64);
        }

        if (string.IsNullOrWhiteSpace(request.LocalPath) || !File.Exists(request.LocalPath))
        {
            throw new InvalidOperationException("A local file path or file content is required.");
        }

        return await File.ReadAllBytesAsync(request.LocalPath, cancellationToken);
    }
}
