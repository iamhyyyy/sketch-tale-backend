using Audit.EntityFramework;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Services;
using sketch_tale.Domain.Common;
using sketch_tale.Domain.Entities;

namespace sketch_tale.Infrastructure.Data;

[AuditDbContext(Mode = AuditOptionMode.OptOut, IncludeEntityObjects = true)]
public class AppDbContext : AuditIdentityDbContext<User, IdentityRole<Guid>, Guid>
{
    private readonly ICurrentUserService _currentUserService;
    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService currentUserService)
        : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<ChildProfile> ChildProfiles => Set<ChildProfile>();
    public DbSet<ParentProfile> ParentProfiles => Set<ParentProfile>();
    public DbSet<ParentProfileSub> ParentProfileSubs => Set<ParentProfileSub>();
    public DbSet<ContentManagerProfile> ContentManagerProfiles => Set<ContentManagerProfile>();

    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    public DbSet<CreditCost> CreditCosts => Set<CreditCost>();
    public DbSet<CreditTransactionLog> CreditTransactionLogs => Set<CreditTransactionLog>();

    public DbSet<Drawing> Drawings => Set<Drawing>();
    public DbSet<CharType> CharTypes => Set<CharType>();
    public DbSet<AICharacterGenerate> AICharacterGenerates => Set<AICharacterGenerate>();
    public DbSet<Character> Characters => Set<Character>();
    

    public DbSet<EducationTheme> EducationThemes => Set<EducationTheme>();
    public DbSet<StoryTemplate> StoryTemplates => Set<StoryTemplate>();
    public DbSet<StoryRoleTemplate> StoryRoleTemplates => Set<StoryRoleTemplate>();
    public DbSet<StoryPageTemplate> StoryPageTemplates => Set<StoryPageTemplate>();
    public DbSet<CharacterSlotTemplate> CharacterSlotTemplates => Set<CharacterSlotTemplate>();
    public DbSet<VocabularyTemplate> VocabularyTemplates => Set<VocabularyTemplate>();
    public DbSet<StoryQuizTemplate> StoryQuizTemplates => Set<StoryQuizTemplate>();

    public DbSet<StoryCustom> StoryCustoms => Set<StoryCustom>();
    public DbSet<StoryRoleCustom> StoryRoleCustoms => Set<StoryRoleCustom>();
    public DbSet<StoryPageCustom> StoryPageCustoms => Set<StoryPageCustom>();
    public DbSet<CharacterSlotCustom> CharacterSlotCustoms => Set<CharacterSlotCustom>();
    public DbSet<VocabularyCustom> VocabularyCustoms => Set<VocabularyCustom>();
    public DbSet<StoryQuizCustom> StoryQuizCustoms => Set<StoryQuizCustom>();

    public DbSet<GeneratedStory> GeneratedStories => Set<GeneratedStory>();
    public DbSet<UserStoryCharacterMapping> UserStoryCharacterMappings => Set<UserStoryCharacterMapping>();
    public DbSet<ChildVocabularyProgress> ChildVocabularyProgresses => Set<ChildVocabularyProgress>();
    public DbSet<ReadingLog> ReadingLogs => Set<ReadingLog>();
    public DbSet<ChildDailyUsageLog> ChildDailyUsageLogs => Set<ChildDailyUsageLog>();
    public DbSet<ChildQuizAnswer> ChildQuizAnswers => Set<ChildQuizAnswer>();

    public DbSet<RestrictedKeyword> RestrictedKeywords => Set<RestrictedKeyword>();
    public DbSet<ProhibitedTheme> ProhibitedThemes => Set<ProhibitedTheme>();
    public DbSet<ContentReport> ContentReports => Set<ContentReport>();
    public DbSet<AIUsageLog> AIUsageLogs => Set<AIUsageLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Đổi tên bảng Identity mặc định, không override property
        modelBuilder.Entity<User>().ToTable("Users");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        // Seed roles với GUID cố định
        var system = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var admin = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var contentM = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var parent = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var child = Guid.Parse("55555555-5555-5555-5555-555555555555");


        modelBuilder.Entity<IdentityRole<Guid>>().HasData(
            new IdentityRole<Guid> { Id = system, Name = "system", NormalizedName = "SYSTEM" },
            new IdentityRole<Guid> { Id = admin, Name = "admin", NormalizedName = "ADMIN" },
            new IdentityRole<Guid> { Id = contentM, Name = "content manager", NormalizedName = "CONTENT MANAGER" },
            new IdentityRole<Guid> { Id = parent, Name = "parent", NormalizedName = "PARENT" },
            new IdentityRole<Guid> { Id = child, Name = "child", NormalizedName = "CHILD" }
        );

        modelBuilder.Entity<ChildProfile>()
            .HasMany(c => c.AllowedThemes)
            .WithMany();

        modelBuilder.Entity<ChildProfile>()
            .HasMany(c => c.StoryTemplateRecommends)
            .WithMany();

        modelBuilder.Entity<StoryPageChoiceTemplate>(entity =>
        {
            entity.HasOne(c => c.SourcePage)
                .WithMany(p => p.OutgoingChoices)
                .HasForeignKey(c => c.SourcePageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.TargetPage)
                .WithMany(p => p.IncomingChoices)
                .HasForeignKey(c => c.TargetPageId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StoryPageChoiceCustom>(entity =>
        {
            entity.HasOne(c => c.SourcePage)
                  .WithMany(p => p.OutgoingChoices) 
                  .HasForeignKey(c => c.SourcePageId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.TargetPage)
                  .WithMany(p => p.IncomingChoices)
                  .HasForeignKey(c => c.TargetPageId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GeneratedStory>(entity =>
        {
            // Ràng buộc XOR: bắt buộc thuộc về Template HOẶC Custom, không được trùng hoặc trống cả hai
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_GeneratedStory_ExclusiveSource",
                """
                ("SourceType" = 1 AND "StoryTemplateId" IS NOT NULL AND "StoryCustomId" IS NULL AND "LastPageCustomId" IS NULL)
                OR
                ("SourceType" = 2 AND "StoryCustomId" IS NOT NULL AND "StoryTemplateId" IS NULL AND "LastPageTemplateId" IS NULL)
                """
            ));

            entity.HasOne(g => g.StoryTemplate)
                .WithMany()
                .HasForeignKey(g => g.StoryTemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(g => g.StoryCustom)
                .WithMany()
                .HasForeignKey(g => g.StoryCustomId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(g => g.LastPageTemplate)
                .WithMany()
                .HasForeignKey(g => g.LastPageTemplateId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(g => g.LastPageCustom)
                .WithMany()
                .HasForeignKey(g => g.LastPageCustomId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<UserStoryCharacterMapping>(entity =>
        {
            // Ràng buộc XOR: Bắt buộc gán vào StoryRoleTemplate HOẶC StoryRoleCustom
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_UserStoryCharacterMapping_ExclusiveRole",
                """
                ("StoryRoleTemplateId" IS NOT NULL AND "StoryRoleCustomId" IS NULL)
                OR
                ("StoryRoleTemplateId" IS NULL AND "StoryRoleCustomId" IS NOT NULL)
                """
            ));

            entity.HasOne(m => m.GeneratedStory)
                .WithMany(g => g.UserStoryCharacterMappings)
                .HasForeignKey(m => m.GeneratedStoryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.StoryRoleTemplate)
                .WithMany()
                .HasForeignKey(m => m.StoryRoleTemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.StoryRoleCustom)
                .WithMany()
                .HasForeignKey(m => m.StoryRoleCustomId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChildVocabularyProgress>(entity =>
        {
            // Ràng buộc XOR: Bắt buộc thuộc về VocabularyTemplate HOẶC VocabularyCustom
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_ChildVocabularyProgress_ExclusiveVocabulary",
                """
                ("VocabularyTemplateId" IS NOT NULL AND "VocabularyCustomId" IS NULL)
                OR
                ("VocabularyTemplateId" IS NULL AND "VocabularyCustomId" IS NOT NULL)
                """
            ));

            // Unique Index chống trùng lặp tiến độ của 1 bé trên cùng 1 từ vựng
            entity.HasIndex(p => new { p.ChildProfileId, p.VocabularyTemplateId })
                .IsUnique()
                .HasFilter("\"VocabularyTemplateId\" IS NOT NULL");

            entity.HasIndex(p => new { p.ChildProfileId, p.VocabularyCustomId })
                .IsUnique()
                .HasFilter("\"VocabularyCustomId\" IS NOT NULL");

            entity.HasOne(p => p.Child)
                .WithMany()
                .HasForeignKey(p => p.ChildProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.VocabularyTemplate)
                .WithMany()
                .HasForeignKey(p => p.VocabularyTemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.VocabularyCustom)
                .WithMany()
                .HasForeignKey(p => p.VocabularyCustomId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChildQuizAnswer>(entity =>
        {
            // Ràng buộc XOR: Bắt buộc thuộc về StoryQuizTemplate HOẶC StoryQuizCustom
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_ChildQuizAnswer_ExclusiveQuiz",
                """
                ("StoryQuizTemplateId" IS NOT NULL AND "StoryQuizCustomId" IS NULL)
                OR
                ("StoryQuizTemplateId" IS NULL AND "StoryQuizCustomId" IS NOT NULL)
                """
            ));

            // Unique Index chống trùng lặp câu trả lời cho cùng 1 câu quiz trong 1 lần đọc
            entity.HasIndex(a => new { a.ReadingLogId, a.StoryQuizTemplateId })
                .IsUnique()
                .HasFilter("\"StoryQuizTemplateId\" IS NOT NULL");

            entity.HasIndex(a => new { a.ReadingLogId, a.StoryQuizCustomId })
                .IsUnique()
                .HasFilter("\"StoryQuizCustomId\" IS NOT NULL");

            entity.HasOne(a => a.Child)
                .WithMany()
                .HasForeignKey(a => a.ChildProfileId)
                .OnDelete(DeleteBehavior.Restrict); // Tránh multiple cascade paths qua ReadingLog

            entity.HasOne(a => a.ReadingLog)
                .WithMany()
                .HasForeignKey(a => a.ReadingLogId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.StoryQuizTemplate)
                .WithMany()
                .HasForeignKey(a => a.StoryQuizTemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.StoryQuizCustom)
                .WithMany()
                .HasForeignKey(a => a.StoryQuizCustomId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        var currentTime = DateTime.UtcNow.AddHours(7);
        var currentUserId = Guid.TryParse(_currentUserService.UserId, out var parsedUserId)
            ? parsedUserId
            : Guid.Empty;

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Metadata.FindProperty(nameof(BaseEntity.CreatedAt)) is not null)
                    entry.Property(nameof(BaseEntity.CreatedAt)).CurrentValue = currentTime;

                if (entry.Metadata.FindProperty(nameof(BaseEntity.CreateBy)) is not null)
                {
                    var createBy = entry.Property(nameof(BaseEntity.CreateBy));
                    if (createBy.CurrentValue is Guid existing && existing == Guid.Empty)
                        createBy.CurrentValue = currentUserId;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                if (entry.Metadata.FindProperty(nameof(BaseEntity.UpdatedAt)) is not null)
                    entry.Property(nameof(BaseEntity.UpdatedAt)).CurrentValue = currentTime;

                if (entry.Metadata.FindProperty(nameof(BaseEntity.UpdateBy)) is not null)
                    entry.Property(nameof(BaseEntity.UpdateBy)).CurrentValue = currentUserId;
            }
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);
    }


}
