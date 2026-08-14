using Codemply.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Data;

public class CodemplyDbContext(DbContextOptions<CodemplyDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Roadmap> Roadmaps => Set<Roadmap>();
    public DbSet<RoadmapTopic> RoadmapTopics => Set<RoadmapTopic>();
    public DbSet<LearningTask> Tasks => Set<LearningTask>();
    public DbSet<QuizResult> QuizResults => Set<QuizResult>();
    public DbSet<ConversationTurn> ConversationTurns => Set<ConversationTurn>();
    public DbSet<LearnerMemoryEntry> LearnerMemoryEntries => Set<LearnerMemoryEntry>();
    public DbSet<CompanionDevice> CompanionDevices => Set<CompanionDevice>();
    public DbSet<CompanionPairingCode> CompanionPairingCodes => Set<CompanionPairingCode>();
    public DbSet<CodeSnapshot> CodeSnapshots => Set<CodeSnapshot>();
    public DbSet<UserApiKey> UserApiKeys => Set<UserApiKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.SubscriptionTier).HasConversion<string>().HasMaxLength(32);
            entity.Property(u => u.EncryptedApiKey).HasMaxLength(2048);
            entity.Property(u => u.ApiKeyProvider).HasConversion<string>().HasMaxLength(32);
            entity.Property(u => u.ApiKeyModel).HasMaxLength(128);
            entity.Property(u => u.EncryptedSpeechKey).HasMaxLength(2048);
            entity.Property(u => u.SpeechRegion).HasMaxLength(64);
            entity.Property(u => u.SpeechVoice).HasMaxLength(128);
            entity.Property(u => u.LocalRuntime).HasConversion<string>().HasMaxLength(32);
            entity.Property(u => u.LocalBaseUrl).HasMaxLength(500);
            entity.Property(u => u.LocalModel).HasMaxLength(200);
        });

        builder.Entity<UserApiKey>(entity =>
        {
            entity.Property(k => k.Provider).HasConversion<string>().HasMaxLength(32);
            entity.Property(k => k.Label).IsRequired().HasMaxLength(80);
            entity.Property(k => k.EncryptedKey).IsRequired().HasMaxLength(2048);
            entity.Property(k => k.Hint).IsRequired().HasMaxLength(64);
            entity.Property(k => k.Model).HasMaxLength(200);

            entity.HasOne(k => k.User)
                .WithMany(u => u.ApiKeys)
                .HasForeignKey(k => k.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(k => k.UserId);
        });

        builder.Entity<Roadmap>(entity =>
        {
            entity.Property(r => r.Topic).IsRequired().HasMaxLength(200);
            entity.Property(r => r.SourceType).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.Stage).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.Style).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.ProjectMode).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.BuildGoal).HasMaxLength(1000);
            entity.Property(r => r.StartingPoint).HasMaxLength(2000);
            entity.Property(r => r.ProjectPath).HasMaxLength(1000);

            entity.HasOne(r => r.User)
                .WithMany(u => u.Roadmaps)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => r.UserId);
        });

        builder.Entity<RoadmapTopic>(entity =>
        {
            entity.Property(t => t.Title).IsRequired().HasMaxLength(300);
            entity.Property(t => t.Summary).HasMaxLength(2000);
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(32);

            entity.HasOne(t => t.Roadmap)
                .WithMany(r => r.Topics)
                .HasForeignKey(t => t.RoadmapId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => new { t.RoadmapId, t.OrderIndex }).IsUnique();
        });

        builder.Entity<LearningTask>(entity =>
        {
            entity.ToTable("Tasks");
            entity.Property(t => t.Description).IsRequired().HasMaxLength(4000);
            entity.Property(t => t.VerificationType).HasConversion<string>().HasMaxLength(32);
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(t => t.Level).HasConversion<string>().HasMaxLength(32);

            entity.HasOne(t => t.RoadmapTopic)
                .WithMany(rt => rt.Tasks)
                .HasForeignKey(t => t.RoadmapTopicId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => new { t.RoadmapTopicId, t.OrderIndex });
        });

        builder.Entity<QuizResult>(entity =>
        {
            entity.Property(q => q.Question).IsRequired().HasMaxLength(2000);
            entity.Property(q => q.LearnerAnswer).IsRequired().HasMaxLength(4000);
            entity.Property(q => q.Feedback).HasMaxLength(4000);

            entity.HasOne(q => q.Task)
                .WithMany(t => t.QuizResults)
                .HasForeignKey(q => q.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(q => q.TaskId);
        });

        builder.Entity<ConversationTurn>(entity =>
        {
            entity.Property(t => t.Role).IsRequired().HasMaxLength(16);
            entity.Property(t => t.Text).IsRequired();

            entity.HasIndex(t => new { t.UserId, t.RoadmapTopicId, t.Sequence }).IsUnique();
        });

        builder.Entity<LearnerMemoryEntry>(entity =>
        {
            entity.Property(e => e.RollingSummary).IsRequired();

            entity.HasIndex(e => new { e.UserId, e.RoadmapId }).IsUnique();
        });

        builder.Entity<CompanionDevice>(entity =>
        {
            entity.Property(d => d.Name).IsRequired().HasMaxLength(200);
            entity.Property(d => d.TokenHash).IsRequired().HasMaxLength(128);
            entity.Property(d => d.WatchedPath).HasMaxLength(1000);

            entity.HasOne(d => d.User)
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(d => d.TokenHash).IsUnique();
            entity.HasIndex(d => d.UserId);
        });

        builder.Entity<CompanionPairingCode>(entity =>
        {
            entity.Property(c => c.Code).IsRequired().HasMaxLength(16);

            entity.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(c => c.Code).IsUnique();
        });

        builder.Entity<CodeSnapshot>(entity =>
        {
            entity.Property(s => s.Diff).IsRequired();
            entity.Property(s => s.FilePaths).IsRequired();
            entity.Property(s => s.Verdict).HasMaxLength(32);

            entity.HasIndex(s => new { s.UserId, s.RoadmapTopicId, s.CapturedAt });
        });
    }
}
