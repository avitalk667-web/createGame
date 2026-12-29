using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PortalX.Server.Content;
using PortalX.Server.Domain;

namespace PortalX.Server.Data;

public class PortalDbContext(DbContextOptions<PortalDbContext> options) : DbContext(options)
{
    public DbSet<GameScenario> Scenarios => Set<GameScenario>();
    public DbSet<PuzzleDefinition> PuzzleDefinitions => Set<PuzzleDefinition>();
    public DbSet<GameRoom> Rooms => Set<GameRoom>();
    public DbSet<PlayerSession> Players => Set<PlayerSession>();
    public DbSet<PuzzleState> PuzzleStates => Set<PuzzleState>();
    public DbSet<GameEvent> Events => Set<GameEvent>();
    public DbSet<GameResult> Results => Set<GameResult>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PaymentEvent> PaymentEvents => Set<PaymentEvent>();
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();
    public DbSet<AdminAuditLog> AdminAuditLog => Set<AdminAuditLog>();
    public DbSet<PlayerScoreEvent> ScoreEvents => Set<PlayerScoreEvent>();
    public DbSet<PersonalLetter> PersonalLetters => Set<PersonalLetter>();
    public DbSet<FaqEntry> Faq => Set<FaqEntry>();
    public DbSet<GameQuestion> GameQuestions => Set<GameQuestion>();
    public DbSet<GameQuestionRevision> GameQuestionRevisions => Set<GameQuestionRevision>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponProduct> CouponProducts => Set<CouponProduct>();
    public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();
    public DbSet<ResultEmailRequest> ResultEmailRequests => Set<ResultEmailRequest>();
    public DbSet<MarketingConsent> MarketingConsents => Set<MarketingConsent>();
    public DbSet<MarketingConsentEvent> MarketingConsentEvents => Set<MarketingConsentEvent>();
    public DbSet<ReferralLink> ReferralLinks => Set<ReferralLink>();
    public DbSet<ReferralVisit> ReferralVisits => Set<ReferralVisit>();
    public DbSet<ReferralClick> ReferralClicks => Set<ReferralClick>();
    public DbSet<CommunityLinkRequest> CommunityLinkRequests => Set<CommunityLinkRequest>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    public DbSet<AppSecret> AppSecrets => Set<AppSecret>();
    public DbSet<MailAccount> MailAccounts => Set<MailAccount>();
    public DbSet<OAuthState> OAuthStates => Set<OAuthState>();
    public DbSet<CouponCampaign> CouponCampaigns => Set<CouponCampaign>();
    public DbSet<CouponCampaignProduct> CouponCampaignProducts => Set<CouponCampaignProduct>();
    public DbSet<PlayerCouponEligibility> PlayerCouponEligibility => Set<PlayerCouponEligibility>();
    public DbSet<CouponEvent> CouponEvents => Set<CouponEvent>();
    public DbSet<DemoSession> DemoSessions => Set<DemoSession>();
    public DbSet<DemoEvent> DemoEvents => Set<DemoEvent>();
    public DbSet<TreasureConfig> TreasureConfigs => Set<TreasureConfig>();
    public DbSet<TreasureWin> TreasureWins => Set<TreasureWin>();
    public DbSet<TreasureGiftProduct> TreasureGiftProducts => Set<TreasureGiftProduct>();
    public DbSet<NewsletterIssue> NewsletterIssues => Set<NewsletterIssue>();
    public DbSet<NewsletterDelivery> NewsletterDeliveries => Set<NewsletterDelivery>();
    public DbSet<NewsletterLink> NewsletterLinks => Set<NewsletterLink>();
    public DbSet<NewsletterTracker> NewsletterTrackers => Set<NewsletterTracker>();
    public DbSet<NewsletterClickEvent> NewsletterClickEvents => Set<NewsletterClickEvent>();
    public DbSet<NewsletterOrderAttribution> NewsletterOrderAttributions => Set<NewsletterOrderAttribution>();
    public DbSet<NewsletterOpenEvent> NewsletterOpenEvents => Set<NewsletterOpenEvent>();
    public DbSet<NewsletterImage> NewsletterImages => Set<NewsletterImage>();
    public DbSet<ReferralGift> ReferralGifts => Set<ReferralGift>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // ---- "סודות הפורטל" mailings and who got each one ----
        b.Entity<NewsletterIssue>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.StatusNote).HasMaxLength(300);
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<NewsletterDelivery>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.ProviderMessageId).HasMaxLength(128);
            e.Property(x => x.Error).HasMaxLength(64);
            // one row per address per mailing: the guard against mailing anyone twice
            e.HasIndex(x => new { x.IssueId, x.Email }).IsUnique();
            e.HasIndex(x => x.At);
            e.HasOne<NewsletterIssue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Cascade);
        });
        // ---- clicks on the links of a mailing, and the purchases they led to ----
        b.Entity<NewsletterLink>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Kind).HasMaxLength(24);
            e.Property(x => x.Category).HasMaxLength(16);
            e.Property(x => x.Label).HasMaxLength(120);
            e.Property(x => x.Destination).HasMaxLength(500);
            e.HasIndex(x => new { x.IssueId, x.Slot }).IsUnique();
            e.HasIndex(x => new { x.IssueId, x.Kind }).IsUnique();
            e.HasOne<NewsletterIssue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<NewsletterTracker>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.Property(x => x.TestEmail).HasMaxLength(254);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.IssueId);
            e.HasIndex(x => x.DeliveryId);
            e.HasOne<NewsletterIssue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<NewsletterDelivery>().WithMany().HasForeignKey(x => x.DeliveryId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<NewsletterClickEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UserAgent).HasMaxLength(256);
            e.Property(x => x.AutomatedReason).HasMaxLength(16);
            e.Property(x => x.AttributionHash).HasMaxLength(64);
            e.HasIndex(x => new { x.IssueId, x.ClickedAt });
            e.HasIndex(x => new { x.TrackerId, x.ClickedAt });
            e.HasIndex(x => x.DeliveryId);
            e.HasIndex(x => x.LinkId);
            e.HasIndex(x => x.AttributionHash);
            e.HasOne<NewsletterIssue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<NewsletterTracker>().WithMany().HasForeignKey(x => x.TrackerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<NewsletterLink>().WithMany().HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<NewsletterOrderAttribution>(e =>
        {
            e.HasKey(x => x.OrderId);
            e.Property(x => x.OrderId).ValueGeneratedNever();
            e.HasIndex(x => x.IssueId);
            e.HasIndex(x => x.ClickId);
            e.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<NewsletterIssue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<NewsletterClickEvent>().WithMany().HasForeignKey(x => x.ClickId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<NewsletterOpenEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UserAgent).HasMaxLength(256);
            e.Property(x => x.AutomatedReason).HasMaxLength(16);
            e.HasIndex(x => new { x.IssueId, x.OpenedAt });
            e.HasIndex(x => new { x.TrackerId, x.OpenedAt });
            e.HasIndex(x => x.DeliveryId);
            e.HasOne<NewsletterIssue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<NewsletterTracker>().WithMany().HasForeignKey(x => x.TrackerId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- the "3 purchases = a game" promo: the gifts the admin marked as given (one row per gift) ----
        b.Entity<ReferralGift>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.GivenBy).HasMaxLength(64);
            e.Property(x => x.Note).HasMaxLength(200);
            e.HasIndex(x => new { x.ReferralLinkId, x.Sequence }).IsUnique();
            e.HasOne<ReferralLink>().WithMany().HasForeignKey(x => x.ReferralLinkId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<NewsletterImage>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.ContentType).HasMaxLength(16);
            e.Property(x => x.CreatedBy).HasMaxLength(64);
            e.HasIndex(x => x.CreatedAt);
        });

        // ---- challenge campaigns ("Challenge 240") and their personal coupons ----
        b.Entity<CouponCampaign>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.DiscountPercentage).HasPrecision(5, 2);
            e.Property(x => x.SourceProductId).HasMaxLength(64);
            e.Property(x => x.Kind).HasMaxLength(32).HasDefaultValue(CampaignKinds.Challenge);
            // one settings row for the taste coupons (and one for the treasure chest), however many admins open the tab at once
            e.HasIndex(x => x.Kind).IsUnique().HasFilter("\"Kind\" IN ('taste', 'treasure')");
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.SourceProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Products).WithOne().HasForeignKey(p => p.CampaignId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CouponCampaigns_Discount", "\"DiscountPercentage\" > 0 AND \"DiscountPercentage\" < 100");
                t.HasCheckConstraint("CK_CouponCampaigns_Validity", "\"ValidityDays\" BETWEEN 1 AND 365");
                t.HasCheckConstraint("CK_CouponCampaigns_Quota", "\"MaxCoupons\" >= 0 AND \"IssuedCouponsCount\" >= 0");
            });
        });
        b.Entity<CouponCampaignProduct>(e =>
        {
            e.HasKey(x => new { x.CampaignId, x.ProductId });
            e.Property(x => x.ProductId).HasMaxLength(64);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<PlayerCouponEligibility>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            // one check per player and campaign: a refresh or a second tab reads the same row
            e.HasIndex(x => new { x.CampaignId, x.PlayerId }).IsUnique();
            e.HasIndex(x => new { x.CampaignId, x.IsEligible });
            e.Property(x => x.BrowserKey).HasMaxLength(64);
            e.Property(x => x.Reason).HasMaxLength(32);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.ConsentVersion).HasMaxLength(32);
            e.Property(x => x.ConsentSource).HasMaxLength(64);
            e.HasOne<CouponCampaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Coupon>().WithMany().HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<GameRoom>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<CouponEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(40);
            e.Property(x => x.Actor).HasMaxLength(64);
            e.Property(x => x.DetailsJson).HasColumnType("jsonb");
            e.HasIndex(x => new { x.CouponId, x.At });
            e.HasOne<Coupon>().WithMany().HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<GameScenario>().HasKey(x => x.Id);
        b.Entity<PuzzleDefinition>().HasKey(x => x.Id);
        b.Entity<PuzzleDefinition>().HasIndex(x => x.ScenarioId);

        b.Entity<GameRoom>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.WorldJson).HasColumnType("jsonb");
            e.HasMany(x => x.Players).WithOne().HasForeignKey(p => p.RoomId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Puzzles).WithOne().HasForeignKey(p => p.RoomId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.EntitlementId).IsUnique().HasFilter("\"EntitlementId\" IS NOT NULL");
            e.Property(x => x.AccessSource).HasDefaultValue("legacy");
            e.Property(x => x.MaxPlayers).HasDefaultValue(4);
            e.HasIndex(x => x.ReferralLinkId);
            e.HasIndex(x => x.FirstStartedAt);
        });

        b.Entity<PlayerSession>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasIndex(x => x.TokenHash).IsUnique();
            // one record per seat in a game: a returning participant can never be stored twice
            e.HasIndex(x => new { x.RoomId, x.Seat }).IsUnique();
            e.Property(x => x.AppearanceJson).HasColumnType("jsonb");
        });

        b.Entity<PuzzleState>().HasKey(x => new { x.RoomId, x.PuzzleId });

        b.Entity<GameEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.RoomId, x.ClientActionId }).IsUnique().HasFilter("\"ClientActionId\" IS NOT NULL");
            e.Property(x => x.PayloadJson).HasColumnType("jsonb");
            e.Property(x => x.ResultJson).HasColumnType("jsonb");
        });

        b.Entity<GameResult>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasIndex(x => x.RoomId);
            e.Property(x => x.AchievementsJson).HasColumnType("jsonb");
        });

        ConfigurePayments(b);

        b.Entity<Product>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(64);
            e.Property(x => x.PriceIls).HasPrecision(10, 2);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.GalleryJson).HasColumnType("jsonb");
            e.Property(x => x.FeaturesJson).HasColumnType("jsonb");
            e.Property(x => x.IncludedJson).HasColumnType("jsonb");
            e.Property(x => x.PreviousPriceIls).HasPrecision(10, 2);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "\"PriceIls\" IS NULL OR \"PriceIls\" > 0");
                // a previous price only next to a current price, and always above it
                t.HasCheckConstraint("CK_Products_PreviousPrice", "\"PreviousPriceIls\" IS NULL OR (\"PriceIls\" IS NOT NULL AND \"PreviousPriceIls\" > \"PriceIls\")");
            });
        });
    }

    private static void ConfigurePayments(ModelBuilder b)
    {
        b.Entity<Order>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Number).UseIdentityByDefaultColumn().HasIdentityOptions(startValue: 1001);
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.PriceSnapshot).HasPrecision(10, 2);
            e.Property(x => x.RefundedAmount).HasPrecision(10, 2);
            e.Property(x => x.OriginalPrice).HasPrecision(10, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(10, 2);
            e.Property(x => x.CouponCode).HasMaxLength(32);
            e.HasIndex(x => x.CouponId);
            e.HasIndex(x => x.DemoSessionId);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.Email).HasMaxLength(200);
            e.HasIndex(x => new { x.Provider, x.ProviderSessionId }).IsUnique().HasFilter("\"ProviderSessionId\" IS NOT NULL");
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.Version).IsRowVersion();
            e.ToTable(t => t.HasCheckConstraint("CK_Orders_Price", "\"PriceSnapshot\" > 0"));
            e.HasIndex(x => x.ReferralLinkId);
            e.Property(x => x.ReferralExclusion).HasMaxLength(32);
            e.Property(x => x.ProviderAuthNumber).HasMaxLength(64);
            e.Property(x => x.ProviderIssue).HasMaxLength(64);
            // one SUMIT payment can never pay for two orders
            e.HasIndex(x => new { x.Provider, x.ProviderTransactionId }).IsUnique()
                .HasFilter("\"Provider\" = 'sumit' AND \"ProviderTransactionId\" IS NOT NULL");
            e.HasOne<ReferralLink>().WithMany().HasForeignKey(x => x.ReferralLinkId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ReferralLink>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Token).HasMaxLength(32);
            e.HasIndex(x => x.Token).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254);
            // one personal link per (normalized) address
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.FirstName).HasMaxLength(40);
            e.Property(x => x.LastName).HasMaxLength(40);
            e.Property(x => x.Source).HasMaxLength(32);
            e.Property(x => x.ConsentVersion).HasMaxLength(32);
            e.Property(x => x.ConsentText).HasMaxLength(500);
            e.Property(x => x.LastEmailStatus).HasMaxLength(24);
            e.Property(x => x.LastEmailError).HasMaxLength(64);
            e.Property(x => x.LastEmailMessageId).HasMaxLength(128);
            e.Property(x => x.CommissionRate).HasPrecision(6, 4);
            e.Property(x => x.FixedCommissionAmount).HasPrecision(10, 2);
            e.HasIndex(x => x.CreatedAt);
        });

        // "טעימה מהפורטל": anonymous sessions and the funnel's events (additive tables; nothing else changes)
        b.Entity<DemoSession>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.Device).HasMaxLength(16);
            e.Property(x => x.Variant).HasMaxLength(8);
            e.Property(x => x.LastEvent).HasMaxLength(40);
            e.Property(x => x.ProductClickedId).HasMaxLength(64);
            e.Property(x => x.ConsentEmail).HasMaxLength(254);
            e.Property(x => x.ConsentVersion).HasMaxLength(32);
            e.HasOne<ReferralLink>().WithMany().HasForeignKey(x => x.ReferralLinkId).OnDelete(DeleteBehavior.SetNull);
        });
        b.Entity<DemoEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasMaxLength(40);
            e.Property(x => x.ProductId).HasMaxLength(64);
            e.Property(x => x.Device).HasMaxLength(16);
            e.Property(x => x.Variant).HasMaxLength(8);
            e.HasIndex(x => new { x.Type, x.At });
            e.HasIndex(x => x.SessionId);
            e.HasOne<DemoSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ReferralVisit>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.LastClickAt);
            e.HasOne<ReferralLink>().WithMany().HasForeignKey(x => x.ReferralLinkId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ReferralClick>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ReferralLinkId, x.At });
            e.HasIndex(x => x.At);
            e.HasOne<ReferralLink>().WithMany().HasForeignKey(x => x.ReferralLinkId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<MarketingConsentEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(254);
            e.HasIndex(x => x.Email);
            e.Property(x => x.Action).HasMaxLength(16);
            e.Property(x => x.Source).HasMaxLength(64);
            e.Property(x => x.ConsentVersion).HasMaxLength(32);
        });

        b.Entity<PaymentEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Provider, x.ProviderEventId }).IsUnique();
            e.HasIndex(x => x.OrderId);
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.Property(x => x.Source).HasMaxLength(16);
        });

        b.Entity<Entitlement>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            // one entitlement per paid order, however many times the provider confirms it
            e.HasIndex(x => x.OrderId).IsUnique().HasFilter("\"OrderId\" IS NOT NULL");
            e.Property(x => x.Version).IsRowVersion();
        });

        b.Entity<PersonalLetter>(e =>
        {
            e.ToTable("PersonalLetters");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ClientLetterId).HasMaxLength(64);
            e.Property(x => x.BodySealed).HasMaxLength(24000);
            e.HasOne<GameRoom>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
            // one letter per participant per round (a double click finds the one already saved)
            e.HasIndex(x => new { x.RoomId, x.Round, x.SenderPlayerId }).IsUnique();
            e.HasIndex(x => x.RecipientPlayerId);
        });

        b.Entity<PlayerScoreEvent>(e =>
        {
            e.ToTable("PlayerScoreEvents");
            e.HasKey(x => x.Id);
            // the same award can never be stored twice (spec Part G §19)
            e.HasIndex(x => new { x.RoomId, x.Round, x.Key }).IsUnique();
        });

        b.Entity<FaqEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Question).HasMaxLength(300);
            e.Property(x => x.Answer).HasMaxLength(3000);
            e.HasIndex(x => x.SortOrder);
        });

        b.Entity<GameQuestion>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ScenarioId).HasMaxLength(64);
            e.Property(x => x.PuzzleId).HasMaxLength(64);
            e.Property(x => x.Zone).HasMaxLength(64);
            e.Property(x => x.Question).HasMaxLength(500);
            e.Property(x => x.Answer).HasMaxLength(100);
            e.Property(x => x.AcceptJson).HasColumnType("jsonb");
            e.Property(x => x.Category).HasMaxLength(60);
            e.Property(x => x.Difficulty).HasMaxLength(20);
            e.HasIndex(x => new { x.ScenarioId, x.PuzzleId, x.SortOrder });
        });

        b.Entity<GameQuestionRevision>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.BeforeJson).HasColumnType("jsonb");
            e.Property(x => x.AfterJson).HasColumnType("jsonb");
            e.HasIndex(x => new { x.QuestionId, x.At });
        });

        b.Entity<Coupon>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Code).HasMaxLength(32);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.Value).HasPrecision(10, 2);
            e.HasMany(x => x.Products).WithOne().HasForeignKey(p => p.CouponId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Coupons_Value", "\"Value\" > 0 AND (\"Kind\" <> 0 OR \"Value\" < 100)"));
            // personal coupons: at most one per player, per address and per browser in each campaign, whatever arrives at once
            e.HasIndex(x => new { x.CampaignId, x.PlayerId }).IsUnique().HasFilter("\"CampaignId\" IS NOT NULL");
            e.HasIndex(x => new { x.CampaignId, x.Email }).IsUnique().HasFilter("\"CampaignId\" IS NOT NULL");
            e.HasIndex(x => new { x.CampaignId, x.BrowserKey }).IsUnique().HasFilter("\"CampaignId\" IS NOT NULL AND \"BrowserKey\" IS NOT NULL");
            // one coupon per finished taste session, whatever arrives at once
            e.HasIndex(x => x.DemoSessionId).IsUnique().HasFilter("\"DemoSessionId\" IS NOT NULL");
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.BrowserKey).HasMaxLength(64);
            e.Property(x => x.CancelledBy).HasMaxLength(64);
            e.Property(x => x.EmailStatus).HasMaxLength(16);
            e.Property(x => x.EmailLastError).HasMaxLength(64);
            e.Property(x => x.EmailMessageId).HasMaxLength(128);
            e.HasOne<CouponCampaign>().WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CouponProduct>(e =>
        {
            e.HasKey(x => new { x.CouponId, x.ProductId });
            e.Property(x => x.ProductId).HasMaxLength(64);
        });

        b.Entity<ResultEmailRequest>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.IdempotencyKey).HasMaxLength(120);
            // one results email per player and round, however often the request or the game's end is repeated
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254);
            e.HasIndex(x => x.Email);
            e.HasIndex(x => x.RequestedAt);
            e.Property(x => x.ScenarioId).HasMaxLength(64);
            e.Property(x => x.ProductId).HasMaxLength(64);
            e.Property(x => x.LastError).HasMaxLength(64);
            e.Property(x => x.ProviderMessageId).HasMaxLength(128);
        });

        b.Entity<MarketingConsent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Email).HasMaxLength(254);
            // one consent record per (normalized) address
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Status);
            e.Property(x => x.Source).HasMaxLength(64);
            e.Property(x => x.ConsentVersion).HasMaxLength(32);
            e.Property(x => x.ConsentText).HasMaxLength(500);
            e.Property(x => x.TokenStamp).HasMaxLength(64);
        });

        b.Entity<CommunityLinkRequest>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasIndex(x => new { x.RoomId, x.Round, x.PlayerId }).IsUnique();
            e.Property(x => x.Source).HasMaxLength(64);
            e.Property(x => x.Email).HasMaxLength(254);
            e.HasIndex(x => x.RequestedAt);
        });

        b.Entity<MailAccount>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(32);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.EncryptedRefreshToken).HasMaxLength(2048);
            e.Property(x => x.KeyFingerprint).HasMaxLength(32);
            e.Property(x => x.Scopes).HasMaxLength(500);
            e.Property(x => x.ConnectedBy).HasMaxLength(64);
            e.Property(x => x.LastError).HasMaxLength(64);
        });

        b.Entity<OAuthState>(e =>
        {
            e.HasKey(x => x.StateHash);
            e.Property(x => x.StateHash).HasMaxLength(64);
            e.Property(x => x.CodeVerifier).HasMaxLength(128);
            e.Property(x => x.BindingHash).HasMaxLength(64);
            e.Property(x => x.AdminName).HasMaxLength(64);
            e.HasIndex(x => x.ExpiresAt);
        });

        b.Entity<SiteSetting>(e =>
        {
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(64);
            e.Property(x => x.Value).HasMaxLength(200);
            e.Property(x => x.UpdatedBy).HasMaxLength(64);
        });

        b.Entity<AppSecret>(e =>
        {
            e.HasKey(x => x.Name);
            e.Property(x => x.Name).HasMaxLength(64);
            e.Property(x => x.Value).HasMaxLength(200);
        });

        b.Entity<CouponRedemption>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            // one use per order; the history stays even when the coupon is switched off
            e.HasIndex(x => x.OrderId).IsUnique();
            e.HasIndex(x => new { x.CouponId, x.Status });
            e.Property(x => x.OriginalPrice).HasPrecision(10, 2);
            e.Property(x => x.Discount).HasPrecision(10, 2);
            e.Property(x => x.FinalPrice).HasPrecision(10, 2);
            e.Property(x => x.ProductId).HasMaxLength(64);
            e.HasOne<Coupon>().WithMany().HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AdminAuditLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.DetailsJson).HasColumnType("jsonb");
        });

        // ---- the treasure chest ----
        b.Entity<TreasureConfig>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.IsActive).IsUnique().HasFilter("\"IsActive\"");
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.FallbackKey).HasMaxLength(32);
            e.Property(x => x.PrizesJson).HasColumnType("jsonb");
            e.Property(x => x.CreatedBy).HasMaxLength(64);
        });

        b.Entity<TreasureWin>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            // one draw per order, whatever retries, refreshes or parallel calls arrive
            e.HasIndex(x => x.OrderId).IsUnique();
            e.HasIndex(x => x.CouponId).IsUnique().HasFilter("\"CouponId\" IS NOT NULL");
            e.HasIndex(x => x.EntitlementId).IsUnique().HasFilter("\"EntitlementId\" IS NOT NULL");
            e.HasIndex(x => new { x.PrizeKey, x.Status });
            e.HasIndex(x => x.Email);
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.DrawnKey).HasMaxLength(32);
            e.Property(x => x.PrizeKey).HasMaxLength(32);
            e.Property(x => x.PrizeKind).HasMaxLength(16);
            e.Property(x => x.FallbackReason).HasMaxLength(32);
            e.Property(x => x.PrizeSnapshotJson).HasColumnType("jsonb");
            e.Property(x => x.GiftProductId).HasMaxLength(64);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.CostIls).HasPrecision(10, 2);
            e.ToTable(t => t.HasCheckConstraint("CK_TreasureWins_Roll", "\"Roll\" BETWEEN 0 AND 9999"));
            e.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<TreasureConfig>().WithMany().HasForeignKey(x => x.ConfigId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Coupon>().WithMany().HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Entitlement>().WithMany().HasForeignKey(x => x.EntitlementId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.GiftProductId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TreasureGiftProduct>(e =>
        {
            e.HasKey(x => x.ProductId);
            e.Property(x => x.ProductId).HasMaxLength(64);
            e.Property(x => x.AddedBy).HasMaxLength(64);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    /// <summary>Applies migrations and mirrors the content files into the scenario tables.</summary>
    public static async Task InitializeAsync(PortalDbContext db, ScenarioCatalog catalog, IEnumerable<ProductSeed> products)
    {
        await MigrationBaseline.ApplyAsync(db);
        await ProductSeed.SeedAsync(db, products);
        await ProductSeed.ApplyFeatureFixesAsync(db);
        foreach (var s in catalog.All)
        {
            var row = await db.Scenarios.FindAsync(s.Id) ?? db.Scenarios.Add(new GameScenario { Id = s.Id }).Entity;
            row.Name = s.Name;
            row.Description = s.Description;
            row.Duration = s.DurationMinutes;
            row.Difficulty = s.Difficulty;
            row.PuzzleIds = JsonSerializer.Serialize(s.Puzzles.Select(p => p.Id));
            row.UpdatedAt = DateTime.UtcNow;

            foreach (var p in s.Puzzles)
            {
                var def = await db.PuzzleDefinitions.FindAsync(p.Id) ?? db.PuzzleDefinitions.Add(new PuzzleDefinition { Id = p.Id }).Entity;
                def.ScenarioId = s.Id;
                def.Order = p.Order;
                def.Type = p.Type;
                def.Zone = p.Zone;
                def.Title = p.Title;
                def.Instructions = p.Instructions;
                def.PublicDataJson = p.PublicData.ToJsonString();
                def.SolutionJson = p.Solution.ToJsonString();
                def.HintsJson = JsonSerializer.Serialize(p.Hints);
                def.SuccessMessage = p.Success;
                def.FailureMessage = p.Failure;
            }
        }
        await db.SaveChangesAsync();
    }
}
