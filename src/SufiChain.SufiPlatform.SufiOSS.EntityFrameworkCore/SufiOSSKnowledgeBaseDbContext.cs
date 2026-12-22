using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiOSS;

/// <summary>
/// KnowledgeBase tables reference HelpDesk projects. The packaged KnowledgeBase
/// context leaves HelpDeskProject on the default table name, while HelpDesk stores
/// projects in SufiHelpDesk.Projects. OSS maps both to the HelpDesk table.
/// </summary>
[ReplaceDbContext(typeof(IKnowledgeBaseDbContext))]
[ConnectionStringName(HelpDeskKnowledgeBaseDbProperties.ConnectionStringName)]
public class SufiOSSKnowledgeBaseDbContext : AbpDbContext<SufiOSSKnowledgeBaseDbContext>, IKnowledgeBaseDbContext
{
    public DbSet<KBArticle> Articles { get; set; } = null!;

    public DbSet<KBArticleTranslation> ArticleTranslations { get; set; } = null!;

    public DbSet<KBArticleVersion> ArticleVersions { get; set; } = null!;

    public DbSet<KBArticleAttachment> ArticleAttachments { get; set; } = null!;

    public SufiOSSKnowledgeBaseDbContext(DbContextOptions<SufiOSSKnowledgeBaseDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureKnowledgeBase();
        builder.Entity<HelpDeskProject>(b =>
        {
            b.ToTable(
                SufiHelpDeskDbProperties.DbTablePrefix + "Projects",
                SufiHelpDeskDbProperties.DbSchema,
                table => table.ExcludeFromMigrations());
            b.ConfigureByConvention();
        });
    }
}
