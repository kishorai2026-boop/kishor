$ErrorActionPreference = "Stop"

$root = [System.IO.Path]::GetFullPath(
    (Join-Path $PSScriptRoot "..\backend\src\Noviq.Rtg.Infrastructure"))

function Write-Cs {
    param([string]$Path,[string]$Content)
    $target = Join-Path $root $Path
    New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
    [IO.File]::WriteAllText($target,$Content.TrimStart(),[Text.UTF8Encoding]::new($false))
    Write-Host "Created: $target"
}

Write-Cs "Persistence\RtgDbContext.cs" @'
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
'@

Write-Cs "Persistence\DesignTimeDbContextFactory.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<RtgDbContext>
{
    public RtgDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("NOVIQ_RTG_CONNECTION_STRING")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=NoviqRtg;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

        var options = new DbContextOptionsBuilder<RtgDbContext>()
            .UseSqlServer(
                connectionString,
                sql => {
                    sql.MigrationsAssembly(typeof(RtgDbContext).Assembly.FullName);
                    sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
                })
            .Options;

        return new RtgDbContext(options);
    }
}
'@

Write-Cs "Persistence\DbInitializer.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class DbInitializer(
    RtgDbContext dbContext,
    ILogger<DbInitializer> logger)
{
    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Applying Noviq RTG database migrations.");
        await dbContext.Database.MigrateAsync(cancellationToken);
        logger.LogInformation("Noviq RTG database migrations completed.");
    }
}
'@

Write-Cs "Persistence\Configurations\UserConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users"); b.HasKey(x => x.Id);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.Property(x => x.NormalizedUserName).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.NormalizedUserName).IsUnique();
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Email).HasMaxLength(254); b.HasIndex(x => x.Email);
        b.Property(x => x.PasswordHash).HasMaxLength(1000).IsRequired();
        b.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
        b.Metadata.FindNavigation(nameof(User.UserRoles))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
'@

Write-Cs "Persistence\Configurations\RoleConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Roles"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
        b.Metadata.FindNavigation(nameof(Role.RolePermissions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
'@

Write-Cs "Persistence\Configurations\PermissionConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b)
    {
        b.ToTable("Permissions"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
    }
}
'@

Write-Cs "Persistence\Configurations\UserRoleConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("UserRoles"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
        b.HasOne<User>().WithMany(nameof(User.UserRoles))
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Role>().WithMany()
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}
'@

Write-Cs "Persistence\Configurations\RolePermissionConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("RolePermissions"); b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
        b.HasOne<Role>().WithMany(nameof(Role.RolePermissions))
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Permission>().WithMany()
            .HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
    }
}
'@

Write-Cs "Persistence\Configurations\RundownConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Rundowns;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RundownConfiguration : IEntityTypeConfiguration<Rundown>
{
    public void Configure(EntityTypeBuilder<Rundown> b)
    {
        b.ToTable("Rundowns"); b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.HasIndex(x => x.ScheduledStartUtc); b.HasIndex(x => x.Status);
        b.HasIndex(x => x.IsDeleted);
        b.Ignore(x => x.TotalPlannedDuration);
        b.Metadata.FindNavigation(nameof(Rundown.Items))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
'@

Write-Cs "Persistence\Configurations\RundownItemConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Rundowns;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RundownItemConfiguration : IEntityTypeConfiguration<RundownItem>
{
    public void Configure(EntityTypeBuilder<RundownItem> b)
    {
        b.ToTable("RundownItems"); b.HasKey(x => x.Id);
        b.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => new { x.RundownId, x.Position }).IsUnique();
        b.HasIndex(x => x.NewsItemId); b.HasIndex(x => x.GraphicsTemplateId);
        b.HasIndex(x => x.IsDeleted);
        b.HasOne<Rundown>().WithMany(nameof(Rundown.Items))
            .HasForeignKey(x => x.RundownId).OnDelete(DeleteBehavior.Cascade);
    }
}
'@

Write-Cs "Persistence\Configurations\NewsItemConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.News;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class NewsItemConfiguration : IEntityTypeConfiguration<NewsItem>
{
    public void Configure(EntityTypeBuilder<NewsItem> b)
    {
        b.ToTable("NewsItems"); b.HasKey(x => x.Id);
        b.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();
        b.Property(x => x.Priority).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.Priority);
        b.HasIndex(x => x.AuthorUserId); b.HasIndex(x => x.AssignedEditorUserId);
        b.HasIndex(x => x.IsDeleted);
        b.Ignore(x => x.CurrentVersion);
        b.Metadata.FindNavigation(nameof(NewsItem.Versions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
'@

Write-Cs "Persistence\Configurations\NewsItemVersionConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.News;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class NewsItemVersionConfiguration : IEntityTypeConfiguration<NewsItemVersion>
{
    public void Configure(EntityTypeBuilder<NewsItemVersion> b)
    {
        b.ToTable("NewsItemVersions"); b.HasKey(x => x.Id);
        b.Property(x => x.Headline).HasMaxLength(300).IsRequired();
        b.Property(x => x.Body).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ChangeNote).HasMaxLength(1000);
        b.HasIndex(x => new { x.NewsItemId, x.VersionNumber }).IsUnique();
        b.HasOne<NewsItem>().WithMany(nameof(NewsItem.Versions))
            .HasForeignKey(x => x.NewsItemId).OnDelete(DeleteBehavior.Cascade);
    }
}
'@

Write-Cs "Persistence\Configurations\GraphicsTemplateConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Graphics;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class GraphicsTemplateConfiguration : IEntityTypeConfiguration<GraphicsTemplate>
{
    public void Configure(EntityTypeBuilder<GraphicsTemplate> b)
    {
        b.ToTable("GraphicsTemplates"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.EngineKey).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.EngineKey).IsUnique();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
        b.Ignore(x => x.CurrentVersion); b.Ignore(x => x.PublishedVersion);
        b.Metadata.FindNavigation(nameof(GraphicsTemplate.Versions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
'@

Write-Cs "Persistence\Configurations\TemplateVersionConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Graphics;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class TemplateVersionConfiguration : IEntityTypeConfiguration<TemplateVersion>
{
    public void Configure(EntityTypeBuilder<TemplateVersion> b)
    {
        b.ToTable("TemplateVersions"); b.HasKey(x => x.Id);
        b.Property(x => x.Markup).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.SchemaJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ChangeNote).HasMaxLength(1000);
        b.HasIndex(x => new { x.GraphicsTemplateId, x.VersionNumber }).IsUnique();
        b.HasIndex(x => x.IsPublished);
        b.HasOne<GraphicsTemplate>().WithMany(nameof(GraphicsTemplate.Versions))
            .HasForeignKey(x => x.GraphicsTemplateId).OnDelete(DeleteBehavior.Cascade);
    }
}
'@

Write-Cs "Persistence\Configurations\GraphicsLayerConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Graphics;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class GraphicsLayerConfiguration : IEntityTypeConfiguration<GraphicsLayer>
{
    public void Configure(EntityTypeBuilder<GraphicsLayer> b)
    {
        b.ToTable("GraphicsLayers"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.BusType).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.DataJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.LastError).HasMaxLength(4000);
        b.HasIndex(x => new { x.ChannelId, x.BusType, x.LayerNumber }).IsUnique();
        b.HasIndex(x => x.LoadedTemplateId); b.HasIndex(x => x.State);
        b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "Persistence\Configurations\ChannelConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Channels;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class ChannelConfiguration : IEntityTypeConfiguration<Channel>
{
    public void Configure(EntityTypeBuilder<Channel> b)
    {
        b.ToTable("Channels"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Key).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Key).IsUnique();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.HasIndex(x => x.AssignedRendererNodeId); b.HasIndex(x => x.IsEnabled);
        b.HasIndex(x => x.IsDeleted); b.Ignore(x => x.PrimaryOutput);
        b.Metadata.FindNavigation(nameof(Channel.OutputProfiles))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
'@

Write-Cs "Persistence\Configurations\OutputProfileConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Channels;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class OutputProfileConfiguration : IEntityTypeConfiguration<OutputProfile>
{
    public void Configure(EntityTypeBuilder<OutputProfile> b)
    {
        b.ToTable("OutputProfiles"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.OutputType).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.ConfigurationJson).HasColumnType("nvarchar(max)").IsRequired();
        b.HasIndex(x => new { x.ChannelId, x.Name }).IsUnique();
        b.HasIndex(x => new { x.ChannelId, x.IsPrimary });
        b.HasIndex(x => x.IsDeleted);
        b.HasOne<Channel>().WithMany(nameof(Channel.OutputProfiles))
            .HasForeignKey(x => x.ChannelId).OnDelete(DeleteBehavior.Cascade);

        b.OwnsOne(x => x.VideoFormat, owned =>
        {
            owned.Property(x => x.Name).HasColumnName("VideoFormatName").HasMaxLength(100);
            owned.Property(x => x.Width).HasColumnName("VideoWidth");
            owned.Property(x => x.Height).HasColumnName("VideoHeight");
            owned.Property(x => x.FrameRateNumerator).HasColumnName("FrameRateNumerator");
            owned.Property(x => x.FrameRateDenominator).HasColumnName("FrameRateDenominator");
            owned.Property(x => x.Interlaced).HasColumnName("VideoInterlaced");
            owned.Property(x => x.DropFrame).HasColumnName("VideoDropFrame");
            owned.Ignore(x => x.FramesPerSecond);
        });
    }
}
'@

Write-Cs "Persistence\Configurations\MediaAssetConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Media;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> b)
    {
        b.ToTable("MediaAssets"); b.HasKey(x => x.Id);
        b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.StorageKey).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => x.StorageKey).IsUnique();
        b.Property(x => x.ContentType).HasMaxLength(255).IsRequired();
        b.Property(x => x.ChecksumSha256).HasMaxLength(64).IsFixedLength().IsRequired();
        b.HasIndex(x => x.ChecksumSha256);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.FailureReason).HasMaxLength(4000);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.UploadedByUserId);
        b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "Persistence\Configurations\ReporterConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Media;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class ReporterConfiguration : IEntityTypeConfiguration<Reporter>
{
    public void Configure(EntityTypeBuilder<Reporter> b)
    {
        b.ToTable("Reporters"); b.HasKey(x => x.Id);
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();
        b.Property(x => x.Designation).HasMaxLength(150);
        b.Property(x => x.Biography).HasMaxLength(5000);
        b.HasIndex(x => x.PortraitMediaAssetId);
        b.HasIndex(x => x.IsActive); b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "Persistence\Configurations\AuditEventConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Audit;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> b)
    {
        b.ToTable("AuditEvents"); b.HasKey(x => x.Id);
        b.Property(x => x.EventType).HasMaxLength(150).IsRequired();
        b.Property(x => x.EntityType).HasMaxLength(150).IsRequired();
        b.Property(x => x.DataJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ActorName).HasMaxLength(250);
        b.Property(x => x.CorrelationId).HasMaxLength(150).IsRequired();
        b.Property(x => x.SourceIpAddress).HasMaxLength(64);
        b.HasIndex(x => x.CorrelationId); b.HasIndex(x => x.OccurredAtUtc);
        b.HasIndex(x => x.ActorUserId);
        b.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}
'@

Write-Cs "Persistence\Configurations\PlayoutCommandConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class PlayoutCommandConfiguration : IEntityTypeConfiguration<PlayoutCommand>
{
    public void Configure(EntityTypeBuilder<PlayoutCommand> b)
    {
        b.ToTable("PlayoutCommands"); b.HasKey(x => x.Id);
        b.Property(x => x.CommandType).HasMaxLength(150).IsRequired();
        b.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.CorrelationId).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.CorrelationId).IsUnique();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.LastDispatchError).HasMaxLength(4000);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.ChannelId);
        b.HasIndex(x => x.RendererNodeId); b.HasIndex(x => x.CreatedCommandAtUtc);
        b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "Persistence\Configurations\CommandAcknowledgementConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class CommandAcknowledgementConfiguration : IEntityTypeConfiguration<CommandAcknowledgement>
{
    public void Configure(EntityTypeBuilder<CommandAcknowledgement> b)
    {
        b.ToTable("CommandAcknowledgements"); b.HasKey(x => x.Id);
        b.Property(x => x.CorrelationId).HasMaxLength(150).IsRequired();
        b.Property(x => x.Message).HasMaxLength(4000);
        b.HasIndex(x => x.PlayoutCommandId).IsUnique();
        b.HasIndex(x => x.CorrelationId); b.HasIndex(x => x.RendererNodeId);
        b.HasIndex(x => x.AcknowledgedAtUtc);
        b.HasOne<PlayoutCommand>().WithOne()
            .HasForeignKey<CommandAcknowledgement>(x => x.PlayoutCommandId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
'@

Write-Cs "Persistence\Configurations\DesiredChannelStateConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class DesiredChannelStateConfiguration : IEntityTypeConfiguration<DesiredChannelState>
{
    public void Configure(EntityTypeBuilder<DesiredChannelState> b)
    {
        b.ToTable("DesiredChannelStates"); b.HasKey(x => x.Id);
        b.Property(x => x.StateJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => x.ChannelId).IsUnique();
        b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "Persistence\Configurations\ActualChannelStateConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class ActualChannelStateConfiguration : IEntityTypeConfiguration<ActualChannelState>
{
    public void Configure(EntityTypeBuilder<ActualChannelState> b)
    {
        b.ToTable("ActualChannelStates"); b.HasKey(x => x.Id);
        b.Property(x => x.StateJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => x.ChannelId).IsUnique();
        b.HasIndex(x => x.RendererNodeId); b.HasIndex(x => x.ReportedAtUtc);
        b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "Persistence\Configurations\RendererNodeConfiguration.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noviq.Rtg.Domain.Playout;

namespace Noviq.Rtg.Infrastructure.Persistence.Configurations;

public sealed class RendererNodeConfiguration : IEntityTypeConfiguration<RendererNode>
{
    public void Configure(EntityTypeBuilder<RendererNode> b)
    {
        b.ToTable("RendererNodes"); b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.MachineName).HasMaxLength(255).IsRequired();
        b.Property(x => x.InstanceKey).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.InstanceKey).IsUnique();
        b.Property(x => x.CapabilitiesJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.LastError).HasMaxLength(4000);
        b.HasIndex(x => x.Status); b.HasIndex(x => x.LastHeartbeatUtc);
        b.HasIndex(x => x.IsEnabled); b.HasIndex(x => x.IsDeleted);
    }
}
'@

Write-Cs "DependencyInjection.cs" @'
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("RtgDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'RtgDatabase' was not configured.");
        }

        services.AddDbContext<RtgDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(RtgDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
            }));

        services.AddScoped<DbInitializer>();
        return services;
    }
}
'@

Write-Host ""
Write-Host "EF Core persistence files created successfully."
Write-Host "Root: $root"
