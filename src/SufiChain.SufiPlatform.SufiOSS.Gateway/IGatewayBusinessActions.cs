namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public interface IGatewayBusinessActions
{
    Task<SaveFileResult> SaveFileAsync(SaveFileRequest request, CancellationToken cancellationToken);

    Task DeleteFileAsync(Guid fileId, CancellationToken cancellationToken);

    Task<LinkFileResult> LinkFileAsync(LinkFileRequest request, CancellationToken cancellationToken);

    Task<UnlinkFileResult> UnlinkFileAsync(UnlinkFileRequest request, CancellationToken cancellationToken);

    Task<ListArticlesResult> ListArticlesAsync(ListArticlesRequest request, CancellationToken cancellationToken);

    Task<PrepareReplyResult> PrepareReplyAsync(PrepareReplyRequest request, CancellationToken cancellationToken);

    Task<int> CountPlatformChatSessionsAsync(CancellationToken cancellationToken);

    Task<ContactSessionResult> FindOrCreateContactSessionAsync(
        ContactSessionRequest request,
        CancellationToken cancellationToken);
}

public sealed class SaveFileRequest
{
    public Guid ProjectId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = "application/octet-stream";
    public string? LocalPath { get; set; }
    public string? ContentBase64 { get; set; }
}

public sealed class SaveFileResult
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public Guid? FolderId { get; set; }
}

public sealed class LinkFileRequest
{
    public Guid FileId { get; set; }
    public Guid TicketId { get; set; }
    public Guid? CommentId { get; set; }
}

public sealed class LinkFileResult
{
    public Guid FileId { get; set; }
    public Guid TicketId { get; set; }
}

public sealed class UnlinkFileRequest
{
    public Guid FileId { get; set; }
}

public sealed class UnlinkFileResult
{
    public Guid FileId { get; set; }
    public Guid? FolderId { get; set; }
    public string FolderPath { get; set; } = "/Unlinked";
}

public sealed class ListArticlesRequest
{
    public Guid? ProjectId { get; set; }
    public string? Query { get; set; }
    public bool RequireVectorSearch { get; set; }
}

public sealed class ListArticlesResult
{
    public bool Unavailable { get; set; }
    public string? Reason { get; set; }
    public List<ArticleItem> Items { get; set; } = [];
}

public sealed class ArticleItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

public sealed class PrepareReplyRequest
{
    public Guid TicketId { get; set; }
    public string Body { get; set; } = string.Empty;
}

public sealed class PrepareReplyResult
{
    public Guid DraftId { get; set; }
    public Guid TicketId { get; set; }
    public bool Sent { get; set; }
}

public sealed class ContactSessionRequest
{
    public Guid ContactId { get; set; }
    public string? Channel { get; set; }
    public string? Title { get; set; }
}

public sealed class ContactSessionResult
{
    public Guid SessionId { get; set; }
    public Guid ContactId { get; set; }
    public bool Created { get; set; }
}
