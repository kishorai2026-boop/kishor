using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Domain.Audit;
using Noviq.Rtg.Domain.Channels;
using Noviq.Rtg.Domain.Graphics;
using Noviq.Rtg.Domain.Media;
using Noviq.Rtg.Domain.News;
using Noviq.Rtg.Domain.Playout;
using Noviq.Rtg.Domain.Rundowns;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class RtgDbContext(DbContextOptions<RtgDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Rundown> Rundowns => Set<Rundown>();
    public DbSet<RundownItem> RundownItems => Set<RundownItem>();
    public DbSet<NewsItem> NewsItems => Set<NewsItem>();
    public DbSet<NewsItemVersion> NewsItemVersions => Set<NewsItemVersion>();
    public DbSet<GraphicsTemplate> GraphicsTemplates => Set<GraphicsTemplate>();
    public DbSet<TemplateVersion> TemplateVersions => Set<TemplateVersion>();
    public DbSet<GraphicsLayer> GraphicsLayers => Set<GraphicsLayer>();
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<OutputProfile> OutputProfiles => Set<OutputProfile>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<Reporter> Reporters => Set<Reporter>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<PlayoutCommand> PlayoutCommands => Set<PlayoutCommand>();
    public DbSet<CommandAcknowledgement> CommandAcknowledgements => Set<CommandAcknowledgement>();
    public DbSet<DesiredChannelState> DesiredChannelStates => Set<DesiredChannelState>();
    public DbSet<ActualChannelState> ActualChannelStates => Set<ActualChannelState>();
    public DbSet<RendererNode> RendererNodes => Set<RendererNode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RtgDbContext).Assembly);
    }
}