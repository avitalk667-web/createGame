namespace PortalX.Server.Domain;

// Data entities per spec §12.

public class GameScenario
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Duration { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public string PuzzleIds { get; set; } = "[]";
    public DateTime UpdatedAt { get; set; }
}

public class PuzzleDefinition
{
    public string Id { get; set; } = "";
    public string ScenarioId { get; set; } = "";
    public int Order { get; set; }
    public string Type { get; set; } = "";
    public string Zone { get; set; } = "";
    public string Title { get; set; } = "";
    public string Instructions { get; set; } = "";
    public string PublicDataJson { get; set; } = "{}";
    public string SolutionJson { get; set; } = "{}";
    public string HintsJson { get; set; } = "[]";
    public string SuccessMessage { get; set; } = "";
    public string FailureMessage { get; set; } = "";
}

public enum RoomPhase { Lobby = 0, Intro = 1, Playing = 2, Completed = 3 }

public class GameRoom
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string ScenarioId { get; set; } = "";
    public RoomPhase Phase { get; set; }
    public Guid? HostPlayerId { get; set; }
    /// <summary>SHA-256 of the one-time host claim token handed to the room creator.</summary>
    public string HostClaimHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? IntroStartedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int Round { get; set; }
    /// <summary>JSON of <see cref="WorldState"/>: inventory, world items, letters, contributions.</summary>
    public string WorldJson { get; set; } = "{}";
    public DateTime UpdatedAt { get; set; }
    /// <summary>Catalog product this game was opened for (null for rooms created before purchases existed).</summary>
    public string? ProductId { get; set; }
    /// <summary>The entitlement that paid for this room; at most one room per entitlement.</summary>
    public Guid? EntitlementId { get; set; }
    /// <summary>"purchase", "free-sample" or "admin-free"; on old rows also "test-checkout" or "legacy" (created before purchases existed, and closed).</summary>
    public string AccessSource { get; set; } = "legacy";
    /// <summary>Participant limit of this game, host included, fixed when it was opened (see GameOptions.MaxPlayers).</summary>
    public int MaxPlayers { get; set; } = 4;
    /// <summary>The personal link of the visit that opened this game (free games), copied on the server when it was opened.</summary>
    public Guid? ReferralLinkId { get; set; }
    /// <summary>
    /// When the game first left the lobby (the players entered the game itself). Set once and never cleared, also by a
    /// replay, so a game counts as started exactly once.
    /// </summary>
    public DateTime? FirstStartedAt { get; set; }
    /// <summary>
    /// Set by an admin to switch this game code off: no one can enter or act in it ("קוד המשחק הזה אינו פעיל"). Nothing is
    /// deleted, and clearing it switches the code on again.
    /// </summary>
    public DateTime? DisabledAt { get; set; }
    /// <summary>The admin who switched the code off (also in the audit log).</summary>
    public string? DisabledBy { get; set; }

    public List<PlayerSession> Players { get; set; } = new();
    public List<PuzzleState> Puzzles { get; set; } = new();
}

public class PlayerSession
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public string Nickname { get; set; } = "";
    public string CharacterId { get; set; } = "";
    public string AppearanceJson { get; set; } = "{}";
    public string TokenHash { get; set; } = "";
    public int Seat { get; set; }
    public bool IsReady { get; set; }
    public bool IsConnected { get; set; }
    public string? ConnectionId { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    /// <summary>Left the lobby before the game started (the record is not used anymore).</summary>
    public bool IsRemoved { get; set; }
    /// <summary>When the connection was lost; the seat stays reserved for GameOptions.SeatHoldMinutes after it.</summary>
    public DateTime? DisconnectedAt { get; set; }
    /// <summary>The seat was given up (explicit leave, freed by the host, or taken after the hold expired).
    /// The record, score and history stay; the same player may come back if a seat is free.</summary>
    public DateTime? SeatReleasedAt { get; set; }
}

public enum PuzzleStatus { Locked = 0, Active = 1, Solved = 2 }

public class PuzzleState
{
    public Guid RoomId { get; set; }
    public string PuzzleId { get; set; } = "";
    public PuzzleStatus Status { get; set; }
    public int Attempts { get; set; }
    public int WrongStreak { get; set; }
    public DateTime? CooldownUntil { get; set; }
    public int HintsRevealed { get; set; }
    public DateTime? SolvedAt { get; set; }
    public Guid? SolvedByPlayerId { get; set; }
}

public class GameEvent
{
    public long Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid? PlayerId { get; set; }
    public string Type { get; set; } = "";
    public string? ClientActionId { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public string ResultJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }
}

public class GameResult
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public string ScenarioId { get; set; } = "";
    public int Round { get; set; }
    public int DurationSeconds { get; set; }
    public int PlayersCount { get; set; }
    public int HintsUsed { get; set; }
    public int WrongAttempts { get; set; }
    public int PuzzlesSolved { get; set; }
    public int PuzzlesTotal { get; set; }
    public string AchievementsJson { get; set; } = "[]";
    public string CompletionType { get; set; } = "success";
    public DateTime CreatedAt { get; set; }
}

/// <summary>Group-wide world state stored as JSON on the room.</summary>
public class WorldState
{
    public List<string> Inventory { get; set; } = new();
    public List<string> WorldItems { get; set; } = new();
    public List<string> PlacedItems { get; set; } = new();
    public List<GoldenLetter> Letters { get; set; } = new();
    public Dictionary<string, int> Contributions { get; set; } = new();
    /// <summary>The room the whole group is in, and since when (moves only when the group continues).</summary>
    public string? CurrentZone { get; set; }
    public DateTime? CurrentZoneSince { get; set; }
    /// <summary>A room that was just opened and waits for the group to press "Continue".</summary>
    public string? PendingZone { get; set; }
    public DateTime? PendingSince { get; set; }
    /// <summary>Shared state of mechanism puzzles (slots, maze, mosaic), by puzzle id.</summary>
    public Dictionary<string, MechanismState> Mechanisms { get; set; } = new();
    /// <summary>Discovered clue ids → the player who found each first.</summary>
    public Dictionary<string, string> Clues { get; set; } = new();
    /// <summary>Scores of the current round (only for scenarios with scoring).</summary>
    public ScoreBoard? Score { get; set; }
    /// <summary>Secret personal tasks completed, as "taskId:playerId" (kept private: never part of the shared state).</summary>
    public List<string> TasksDone { get; set; } = new();
    /// <summary>
    /// The admin's questions this round uses, by puzzle — copied when the game started, so later edits never change it.
    /// The answers stay on the server.
    /// </summary>
    public Dictionary<string, QuestionUse> Questions { get; set; } = new();
    /// <summary>
    /// Values drawn for this game only (the free game's book digits and arrow), from which its code is made. Kept on the
    /// server: never part of the shared state. Null for every scenario that draws none (and then not even written).
    /// </summary>
    public Dictionary<string, string>? Secrets { get; set; }
}

/// <summary>One admin question as a game uses it (a copy of a GameQuestion version).</summary>
public sealed class QuestionUse
{
    public Guid QuestionId { get; set; }
    public int Version { get; set; }
    /// <summary>The public field it replaces ("question" or "riddle").</summary>
    public string Field { get; set; } = "question";
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    public List<string> Accept { get; set; } = new();
    public int? Points { get; set; }
    /// <summary>The answer buttons of a multiple-choice question, with the right one in place of the built-in answer.</summary>
    public List<string>? Options { get; set; }
}

public sealed class MechanismState
{
    /// <summary>Slots: slot id → item id, and slot id → player who placed it.</summary>
    public Dictionary<string, string> Slots { get; set; } = new();
    public Dictionary<string, string> SlotBy { get; set; } = new();
    /// <summary>Slots with an activate button: all parts are in the right places.</summary>
    public bool Ready { get; set; }
    /// <summary>Values revealed once every slot is filled (e.g. digits on the backs of the dreidels), by slot id.</summary>
    public Dictionary<string, string> Backs { get; set; } = new();
    /// <summary>Maze: key position [row, col], lever states, symbols passed in order.</summary>
    public List<int> Key { get; set; } = new();
    public List<bool> Levers { get; set; } = new();
    public int Progress { get; set; }
    /// <summary>Mosaic: quarter turns of each stone.</summary>
    public List<int> Rotations { get; set; } = new();
    /// <summary>Scales: where the beam leans (-1 left pan heavier, 0 level, 1 right pan heavier).</summary>
    public int Tilt { get; set; }
    /// <summary>Something the solved mechanism reveals, e.g. the code in the maze's collection box.</summary>
    public string? Revealed { get; set; }
    /// <summary>
    /// "Check the arrangement" (the pedestals of the hall): for each checked place, whether its item is right. Set only by
    /// the server's check and cleared when that place changes; a right item stays where it is.
    /// </summary>
    public Dictionary<string, bool> Verdict { get; set; } = new();
    /// <summary>
    /// Goes up with every change the server accepts, and who made the last one. A client may send the version it saw: an
    /// action based on an older view (someone else changed it in the meantime) is refused, so nobody overwrites a change
    /// they have not seen yet.
    /// </summary>
    public int Rev { get; set; }
    public string? LastById { get; set; }
    public string? LastBy { get; set; }
    /// <summary>Inspection: objects already examined, and those whose hidden symbol was uncovered (target ids).</summary>
    public List<string> Found { get; set; } = new();
    public List<string> Symbols { get; set; } = new();
    /// <summary>
    /// Maze: the player moving the key and until when (a short hold, renewed by each step and ended on release); while it
    /// lasts, the others cannot move the key. The spinning dreidel uses ControlUntil for the moment it stops (no new spin
    /// before), so everyone sees each letter it stops on.
    /// </summary>
    public string? Controller { get; set; }
    public DateTime? ControlUntil { get; set; }
    /// <summary>
    /// The pendulum (free game): when the current round's swing started (server time — every client draws the swing from
    /// it), whether it is swinging, the misses so far (after a few the target zone widens) and where it stopped.
    /// Progress counts the successful stops (one per round).
    /// </summary>
    public DateTime? StartedAt { get; set; }
    public bool Running { get; set; }
    public int Misses { get; set; }
    public double? FrozenAngle { get; set; }
    /// <summary>
    /// The rune chain (free game): the sequence of the current stage as everyone may see it (a symbol shown "in the dark"
    /// is "?" — only its holder knows it), and the symbols pressed so far in this attempt. StartedAt is when the stage's
    /// lights begin (every client plays them from it on the server's clock); Progress is the stage; Misses the wrong tries.
    /// </summary>
    public List<string>? Shown { get; set; }
    public List<string>? Input { get; set; }
}

/// <summary>Personal and group score of a round. The server is the only authority (spec Part G §19).</summary>
public sealed class ScoreBoard
{
    public Dictionary<string, int> Personal { get; set; } = new();
    /// <summary>Puzzles, mechanisms and answers each player completed (contributions and tie-break).</summary>
    public Dictionary<string, int> Solved { get; set; } = new();
    public Dictionary<string, int> Rooms { get; set; } = new();
    public int Group { get; set; }
    /// <summary>Every award given this round; its key makes each award happen at most once.</summary>
    public List<ScoreEntry> Log { get; set; } = new();
}

public sealed record ScoreEntry(string Key, string? PlayerId, string Kind, string Type, int Points, string Reason, string? Zone, string? PuzzleId, DateTime At);

/// <summary>Every score award, stored once (unique per room, round and key) — spec Part H PlayerScoreEvents.</summary>
public class PlayerScoreEvent
{
    public long Id { get; set; }
    public Guid RoomId { get; set; }
    public int Round { get; set; }
    /// <summary>Null for group points.</summary>
    public Guid? PlayerId { get; set; }
    public string Kind { get; set; } = "personal";
    public string Type { get; set; } = "";
    public int Points { get; set; }
    public string? Zone { get; set; }
    public string? PuzzleId { get; set; }
    public string Key { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public record GoldenLetter(string Letter, string Zone);

public enum ProductStatus { Draft = 0, Published = 1, Hidden = 2 }

/// <summary>A purchasable game in the shared catalog. Prices live here only, never in the client.</summary>
public class Product
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Tagline { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>Price in ILS for one group game; null = not set yet (cannot be sold).</summary>
    public decimal? PriceIls { get; set; }
    /// <summary>
    /// Optional "was" price shown struck through next to PriceIls (a sale). Display only: it is never charged,
    /// never sent to payment and never used for coupons. Null = no previous price; when set it is above PriceIls.
    /// </summary>
    public decimal? PreviousPriceIls { get; set; }
    public string Currency { get; set; } = "ILS";
    public string CoverImage { get; set; } = "";
    /// <summary>JSON array of { src, caption }.</summary>
    public string GalleryJson { get; set; } = "[]";
    /// <summary>JSON array of short feature chips.</summary>
    public string FeaturesJson { get; set; } = "[]";
    /// <summary>JSON array of "what's included" lines.</summary>
    public string IncludedJson { get; set; } = "[]";
    public ProductStatus Status { get; set; }
    public int MinPlayers { get; set; } = 1;
    public int MaxPlayers { get; set; } = 4;
    /// <summary>Approximate play time in minutes, shown on the game's card and page ("כ־60 דקות"); null = not set, nothing is shown.</summary>
    public int? DurationMinutes { get; set; }
    /// <summary>The play time is a minimum ("כ־60 דקות ומעלה").</summary>
    public bool DurationIsMinimum { get; set; }
    /// <summary>A free trial game: started without payment, never sold, never revenue.</summary>
    public bool IsFree { get; set; }
    public string GameType { get; set; } = "escape-room-3d";
    /// <summary>Scenario that runs when the game is played; null or unknown = not playable yet.</summary>
    public string? ScenarioId { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>When the game opens for purchase (UTC; entered by the admin in Israel time). Null = no opening time, as before.</summary>
    public DateTime? SaleOpensAt { get; set; }
    /// <summary>Whether the game is shown on the site before its opening time (without a working purchase button).</summary>
    public bool ShowBeforeSale { get; set; } = true;
    /// <summary>Sales paused by the admin: no new order can be created while it is on.</summary>
    public bool SalePaused { get; set; }
}

public enum OrderStatus { Pending = 0, Paid = 1, Failed = 2, Cancelled = 3, Refunded = 4 }

/// <summary>
/// A guest purchase of one group game. No customer account: the buyer proves ownership with a secret
/// order key (only its hash is stored). The price is copied from the catalog when the order is created.
/// </summary>
public class Order
{
    public Guid Id { get; set; }
    /// <summary>Short public order number shown to the buyer and the admin.</summary>
    public long Number { get; set; }
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal PriceSnapshot { get; set; }
    public string Currency { get; set; } = "ILS";
    public OrderStatus Status { get; set; }
    public string Provider { get; set; } = "";
    /// <summary>True when paid through a test/sandbox provider: never revenue, never unlocks production games.</summary>
    public bool IsTest { get; set; }
    public string? ProviderSessionId { get; set; }
    public string? ProviderTransactionId { get; set; }
    /// <summary>Optional, only for the receipt / support. Never a login.</summary>
    public string? Email { get; set; }
    public string AccessKeyHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? FailedAt { get; set; }
    public DateTime? RefundedAt { get; set; }
    public decimal? RefundedAmount { get; set; }
    /// <summary>Catalog price before a coupon (PriceSnapshot is what is charged). Null for orders created before coupons.</summary>
    public decimal? OriginalPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? CouponCode { get; set; }
    public Guid? CouponId { get; set; }
    /// <summary>
    /// The personal link this purchase came through: copied on the server from the visit's referral session when the
    /// checkout started (never from the browser or the payment provider's return). At most one per order.
    /// </summary>
    public Guid? ReferralLinkId { get; set; }
    public DateTime? ReferralAttributedAt { get; set; }
    /// <summary>Why the order does not count for its link although it came through it (e.g. "self-purchase"); null = counts.</summary>
    public string? ReferralExclusion { get; set; }
    /// <summary>The free taste (/demo) this checkout came from: copied on the server from the browser's demo cookie, never sent by it.</summary>
    public Guid? DemoSessionId { get; set; }
    /// <summary>The provider's customer, document and authorization of the verified payment. Never any card details.</summary>
    public long? ProviderCustomerId { get; set; }
    public long? ProviderDocumentId { get; set; }
    public long? ProviderDocumentNumber { get; set; }
    public string? ProviderAuthNumber { get; set; }
    /// <summary>When the provider itself confirmed this payment, server to server.</summary>
    public DateTime? PaymentVerifiedAt { get; set; }
    /// <summary>When the provider's payment link stops working; set only for providers whose links expire.</summary>
    public DateTime? CheckoutExpiresAt { get; set; }
    /// <summary>The last time this order was checked against the provider (limits the number of calls).</summary>
    public DateTime? LastReconciledAt { get; set; }
    /// <summary>Something the admin must handle, e.g. "document-missing" or "second-payment:123"; null = nothing.</summary>
    public string? ProviderIssue { get; set; }
    /// <summary>Optimistic concurrency (PostgreSQL xmin).</summary>
    public uint Version { get; set; }
}

/// <summary>Every payment notification received, verified or not; the unique (Provider, ProviderEventId) blocks replays.</summary>
public class PaymentEvent
{
    public long Id { get; set; }
    public string Provider { get; set; } = "";
    public string ProviderEventId { get; set; } = "";
    public Guid? OrderId { get; set; }
    public string Type { get; set; } = "";
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public string? ProviderTransactionId { get; set; }
    public bool IsTest { get; set; }
    /// <summary>"applied", "ignored:..." or "rejected:...".</summary>
    public string Result { get; set; } = "";
    /// <summary>What led to this event: "ipn", "return", "sweep", "admin", ... ; null = the provider's own signed notification.</summary>
    public string? Source { get; set; }
    public DateTime ReceivedAt { get; set; }
}

/// <summary>Where a right to play came from. AdminFree is a room the admin opened without payment. TestCheckout is kept only to read old rows: nothing creates it.</summary>
public enum EntitlementSource { Purchase = 0, AdminFree = 1, TestCheckout = 2, TreasureReward = 3 }

/// <summary>The right to open group games of one product, created only after a verified payment (or by the admin).</summary>
public class Entitlement
{
    public Guid Id { get; set; }
    public string ProductId { get; set; } = "";
    public Guid? OrderId { get; set; }
    public EntitlementSource Source { get; set; }
    public int SessionsAllowed { get; set; } = 1;
    public int SessionsUsed { get; set; }
    public bool IsTest { get; set; }
    public bool Revoked { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public uint Version { get; set; }
}

/// <summary>Important admin actions (spec §16): free games, product/price changes, access changes, logins.</summary>
public class AdminAuditLog
{
    public long Id { get; set; }
    public string AdminName { get; set; } = "";
    public string Action { get; set; } = "";
    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    /// <summary>Non-sensitive details only (never passwords or payment data).</summary>
    public string DetailsJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// A question added by the admin to the home page FAQ. The built-in questions ship with the site
/// (Content/faq.he.json) and are never stored here, so they cannot be removed by editing these rows.
/// </summary>
public class FaqEntry
{
    public Guid Id { get; set; }
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    public int SortOrder { get; set; }
    public bool Published { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// A question of a game that the admin manages (not the site's FAQ): it replaces the built-in question and answer of one
/// answer puzzle ("slot") in new games. Several may wait for the same puzzle; the first active one by order is used.
/// A game keeps the version it started with, so an edit never changes a game in progress or one that ended.
/// </summary>
public class GameQuestion
{
    public Guid Id { get; set; }
    public string ScenarioId { get; set; } = "";
    public string PuzzleId { get; set; } = "";
    public string Zone { get; set; } = "";
    public string Question { get; set; } = "";
    /// <summary>Checked only on the server; never sent to players.</summary>
    public string Answer { get; set; } = "";
    /// <summary>Other accepted answers, a JSON array of strings.</summary>
    public string AcceptJson { get; set; } = "[]";
    public string Category { get; set; } = "";
    public string Difficulty { get; set; } = "";
    /// <summary>Personal points for the right answer; null = the game's usual value.</summary>
    public int? Points { get; set; }
    public int SortOrder { get; set; }
    public bool Active { get; set; }
    /// <summary>Goes up with every saved change; a game records the version it used.</summary>
    public int Version { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}

/// <summary>The question as it was before and after every change, with who changed it and when.</summary>
public class GameQuestionRevision
{
    public long Id { get; set; }
    public Guid QuestionId { get; set; }
    public int Version { get; set; }
    /// <summary>"created" or "updated".</summary>
    public string Action { get; set; } = "";
    public string? BeforeJson { get; set; }
    public string AfterJson { get; set; } = "";
    public string Admin { get; set; } = "";
    public DateTime At { get; set; }
}

public enum CouponKind { Percent = 0, Fixed = 1 }

/// <summary>A discount code for chosen products. The price after the discount is always computed by the server.</summary>
public class Coupon
{
    public Guid Id { get; set; }
    /// <summary>Upper-case, unique.</summary>
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Note { get; set; }
    public CouponKind Kind { get; set; }
    /// <summary>Percent (1–99) or a fixed amount in ILS.</summary>
    public decimal Value { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    /// <summary>Total successful uses allowed; null = unlimited.</summary>
    public int? MaxRedemptions { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<CouponProduct> Products { get; set; } = new();

    // ---- a personal coupon of a challenge campaign ("Challenge 240"); all null for the admin's ordinary coupons ----
    /// <summary>The challenge campaign that issued this personal coupon; null = an ordinary coupon made by the admin.</summary>
    public Guid? CampaignId { get; set; }
    /// <summary>The address the personal coupon was issued to (lower-cased); one coupon per address and campaign.</summary>
    public string? Email { get; set; }
    /// <summary>The player (seat) whose game earned it; one coupon per player and campaign.</summary>
    public Guid? PlayerId { get; set; }
    public Guid? RoomId { get; set; }
    /// <summary>SHA-256 of the browser id that asked for it (never the id itself); one coupon per browser and campaign.</summary>
    public string? BrowserKey { get; set; }
    public int? FinalScore { get; set; }
    /// <summary>When the admin cancelled it (it stops working; the record stays).</summary>
    public DateTime? CancelledAt { get; set; }
    public string? CancelledBy { get; set; }
    /// <summary>The coupon email: "pending", "sending", "sent", "failed" or "uncertain"; null = not a personal coupon.</summary>
    public string? EmailStatus { get; set; }
    public DateTime? EmailSentAt { get; set; }
    public DateTime? EmailLastAttemptAt { get; set; }
    public int EmailAttempts { get; set; }
    public string? EmailLastError { get; set; }
    public string? EmailMessageId { get; set; }
    /// <summary>The finished free taste (/demo) that earned this personal coupon; at most one coupon per taste session.</summary>
    public Guid? DemoSessionId { get; set; }
}

/// <summary>
/// A challenge campaign ("Challenge 240"): a player of the free game whose final personal score reaches the minimum gets
/// one personal coupon. Every setting is the admin's; a change applies to new coupons only — an issued coupon keeps its
/// own discount, games and expiry.
/// </summary>
/// <summary>Where a campaign's personal coupons come from. Each kind keeps its own settings and its own coupons.</summary>
public static class CampaignKinds
{
    /// <summary>"Challenge 240": a high score in the free game.</summary>
    public const string Challenge = "challenge-240";
    /// <summary>Finishing the free taste of the portal (/demo).</summary>
    public const string Taste = "taste";
    /// <summary>A prize of the treasure chest after a paid purchase ("תיבת האוצר").</summary>
    public const string Treasure = "treasure";
}

public class CouponCampaign
{
    public Guid Id { get; set; }
    /// <summary>CampaignKinds: which path issues this campaign's coupons (existing rows are the challenge).</summary>
    public string Kind { get; set; } = CampaignKinds.Challenge;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>The campaign is on: the entry popup and the progress are shown and coupons may be issued.</summary>
    public bool IsActive { get; set; }
    /// <summary>Issuing stopped by the admin while the campaign stays on (nothing new is issued).</summary>
    public bool IssuingPaused { get; set; }
    /// <summary>The lowest final score that earns a coupon (inclusive): 241 = "more than 240".</summary>
    public int MinimumScore { get; set; } = 241;
    public decimal DiscountPercentage { get; set; } = 10;
    public int ValidityDays { get; set; } = 8;
    /// <summary>The most coupons the campaign may ever issue; 0 = not set yet (nothing can be issued).</summary>
    public int MaxCoupons { get; set; }
    /// <summary>Coupons issued so far; raised in the same transaction as each new coupon, under the campaign's row lock.</summary>
    public int IssuedCouponsCount { get; set; }
    /// <summary>The free game (product id) whose score counts.</summary>
    public string SourceProductId { get; set; } = "";
    public bool ShowEntryPopup { get; set; } = true;
    public bool ShowProgress { get; set; } = true;
    /// <summary>When the campaign was first switched on (the start of its statistics).</summary>
    public DateTime? StartedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<CouponCampaignProduct> Products { get; set; } = new();
}

/// <summary>The paid games a campaign's coupons apply to.</summary>
public class CouponCampaignProduct
{
    public Guid CampaignId { get; set; }
    public string ProductId { get; set; } = "";
}

/// <summary>
/// The eligibility check of one player in one campaign: their final score as the server read it from the game, whether
/// it qualified, and the address and separate marketing consent they gave. One row per player and campaign.
/// </summary>
public class PlayerCouponEligibility
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid PlayerId { get; set; }
    public Guid RoomId { get; set; }
    public int Round { get; set; }
    public string? BrowserKey { get; set; }
    public int FinalScore { get; set; }
    public bool IsEligible { get; set; }
    /// <summary>Why not, when not eligible: "score" (below the minimum).</summary>
    public string? Reason { get; set; }
    public string? Email { get; set; }
    public Guid? CouponId { get; set; }
    /// <summary>The separate marketing box (never ticked in advance), as it was answered here.</summary>
    public bool MarketingConsent { get; set; }
    public DateTime? ConsentAt { get; set; }
    public string? ConsentVersion { get; set; }
    public string? ConsentSource { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>The history of one personal coupon: issued, mailed, resent, cancelled (append-only).</summary>
public class CouponEvent
{
    public long Id { get; set; }
    public Guid CouponId { get; set; }
    /// <summary>"issued", "email-sent", "email-failed", "email-uncertain", "resend-requested", "cancelled".</summary>
    public string Action { get; set; } = "";
    /// <summary>"system", "player" or the admin's name.</summary>
    public string Actor { get; set; } = "";
    public string DetailsJson { get; set; } = "{}";
    public DateTime At { get; set; }
}

/// <summary>The products a coupon applies to (one or more, chosen explicitly).</summary>
public class CouponProduct
{
    public Guid CouponId { get; set; }
    public string ProductId { get; set; } = "";
}

public enum RedemptionStatus { Reserved = 0, Redeemed = 1, Released = 2, Refunded = 3 }

/// <summary>
/// One use of a coupon, tied to one order. Reserved while the order waits for payment (so two buyers cannot both take
/// the last use), redeemed when paid, released when the payment fails or the reservation expires, refunded on refund.
/// The prices are stored as they were at the time, so later price changes never rewrite a past order.
/// </summary>
public class CouponRedemption
{
    public Guid Id { get; set; }
    public Guid CouponId { get; set; }
    public Guid OrderId { get; set; }
    public string ProductId { get; set; } = "";
    public decimal OriginalPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal FinalPrice { get; set; }
    public RedemptionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime ReservedUntil { get; set; }
}

/// <summary>Uncertain: the connection broke after the request went out — it may have been sent, so it is not retried automatically.</summary>
public enum ResultEmailStatus { Pending = 0, Sending = 1, Sent = 2, Failed = 3, Uncertain = 4 }

/// <summary>
/// A player's request to get the results of a finished game by email — a service email, never marketing consent.
/// One request per player and round (<see cref="IdempotencyKey"/>), so a refresh or a repeated finish never sends twice.
/// </summary>
public class ResultEmailRequest
{
    public Guid Id { get; set; }
    /// <summary>"{roomId}:{round}:{playerId}" — unique.</summary>
    public string IdempotencyKey { get; set; } = "";
    public Guid RoomId { get; set; }
    public int Round { get; set; }
    public Guid PlayerId { get; set; }
    public Guid? GameResultId { get; set; }
    public string ScenarioId { get; set; } = "";
    public string? ProductId { get; set; }
    /// <summary>Lower-cased and trimmed.</summary>
    public string Email { get; set; } = "";
    public bool ResultsRequested { get; set; } = true;
    public DateTime? GameEndedAt { get; set; }
    public DateTime RequestedAt { get; set; }
    public ResultEmailStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? SentAt { get; set; }
    /// <summary>The id Gmail returned for the sent message (proof the provider accepted it).</summary>
    public string? ProviderMessageId { get; set; }
    /// <summary>A short error code only (never the address or the server's message text).</summary>
    public string? LastError { get; set; }
}

public enum ConsentStatus { Active = 0, Revoked = 1, PendingVerification = 2 }

/// <summary>
/// Explicit consent to marketing email, kept apart from result emails. One row per address: a revoked address stays
/// revoked (and is never mailed) until its owner ticks the consent box again.
/// </summary>
public class MarketingConsent
{
    public Guid Id { get; set; }
    /// <summary>Lower-cased and trimmed; unique.</summary>
    public string Email { get; set; } = "";
    public ConsentStatus Status { get; set; }
    public DateTime ConsentedAt { get; set; }
    /// <summary>Where it was given: the game (scenario id) it was ticked in.</summary>
    public string Source { get; set; } = "";
    public Guid? SourceRoomId { get; set; }
    public string ConsentVersion { get; set; } = "";
    public string ConsentText { get; set; } = "";
    public DateTime? RevokedAt { get; set; }
    /// <summary>Changes on every new consent; part of the signed unsubscribe link, so old links stop working.</summary>
    public string TokenStamp { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// A request to get the link of the updates group. It records only that the link was asked for and shown —
/// never that the person joined the group (that cannot be known).
/// </summary>
public class CommunityLinkRequest
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public int Round { get; set; }
    public Guid PlayerId { get; set; }
    public string Source { get; set; } = "";
    /// <summary>Only when the player also gave an address in the same form.</summary>
    public string? Email { get; set; }
    public DateTime RequestedAt { get; set; }
}

/// <summary>A choice the admin makes for the whole site (e.g. how new orders are paid). No row = the default.</summary>
public class SiteSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>Server-only secrets that must survive restarts (e.g. the key that signs unsubscribe links).</summary>
public class AppSecret
{
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public enum MailAccountStatus { NotConnected = 0, Connected = 1, NeedsReconnect = 2 }

/// <summary>
/// The connected sending mailbox (one row, Id "gmail"). The refresh token is stored only encrypted (AES-GCM, key from
/// GOOGLE_TOKEN_ENCRYPTION_KEY, bound to the mailbox address); access tokens are never stored.
/// </summary>
public class MailAccount
{
    public string Id { get; set; } = "gmail";
    public string Email { get; set; } = "";
    public MailAccountStatus Status { get; set; }
    public string? EncryptedRefreshToken { get; set; }
    /// <summary>A fingerprint of the encryption key the token was sealed with (not the key): a changed key means reconnect.</summary>
    public string? KeyFingerprint { get; set; }
    public string Scopes { get; set; } = "";
    public DateTime? ConnectedAt { get; set; }
    public string? ConnectedBy { get; set; }
    /// <summary>A short error code only (e.g. "invalid_grant"), never a token or Google's full reply.</summary>
    public string? LastError { get; set; }
    public DateTime? LastErrorAt { get; set; }
    public DateTime? LastSendAt { get; set; }
    public DateTime? LastTestSentAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// One OAuth authorization attempt: the state (stored as a hash), the PKCE verifier, the browser binding (hash) and
/// a short expiry. Single use — a used or expired state is refused.
/// </summary>
public class OAuthState
{
    public string StateHash { get; set; } = "";
    public string CodeVerifier { get; set; } = "";
    public string BindingHash { get; set; } = "";
    public string AdminName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

public enum ReferralLinkStatus { Active = 0, Disabled = 1 }

/// <summary>Kept for a later commission plan. Nothing is paid today: the mode is always None.</summary>
public enum CommissionMode { None = 0, Percent = 1, Fixed = 2 }

/// <summary>
/// A personal marketing link ("/r/{Token}"). One per normalized email address. The token is random (128 bits) and says
/// nothing about its owner; it never changes, also when the link is sent again.
/// </summary>
public class ReferralLink
{
    public Guid Id { get; set; }
    public string Token { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    /// <summary>Lower-cased and trimmed; unique.</summary>
    public string Email { get; set; } = "";
    public ReferralLinkStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DisabledAt { get; set; }
    /// <summary>Where the link was made (the site's form).</summary>
    public string Source { get; set; } = "";
    public bool MarketingConsent { get; set; }
    public DateTime? ConsentAt { get; set; }
    public string ConsentVersion { get; set; } = "";
    public string ConsentText { get; set; } = "";
    public DateTime? TermsAcceptedAt { get; set; }
    public DateTime? LastEmailAt { get; set; }
    /// <summary>"sent" (Gmail confirmed), "failed", "uncertain" or "not-configured"; null = never tried.</summary>
    public string? LastEmailStatus { get; set; }
    public string? LastEmailError { get; set; }
    public string? LastEmailMessageId { get; set; }
    public int EmailsSent { get; set; }
    // a later commission plan — not active: nothing is calculated or paid
    public CommissionMode CommissionMode { get; set; }
    public decimal? CommissionRate { get; set; }
    public decimal? FixedCommissionAmount { get; set; }
    public bool CommissionEnabled { get; set; }
}

/// <summary>
/// One visit that opened a personal link. The browser holds only a random visit token in a session cookie; which link
/// it points to stays here. A later link in the same visit replaces it (last click).
/// </summary>
public class ReferralVisit
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = "";
    public Guid ReferralLinkId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastClickAt { get; set; }
}

/// <summary>
/// One entry to the site through a personal link: a new visit, or a visit that switched to this link. Kept (unlike the
/// short-lived visit itself) so the admin can count entries per link and over time. Holds no visitor details.
/// </summary>
public class ReferralClick
{
    public long Id { get; set; }
    public Guid ReferralLinkId { get; set; }
    public DateTime At { get; set; }
}

/// <summary>Append-only history of marketing consent: every grant and every revocation, kept for audit.</summary>
public class MarketingConsentEvent
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    /// <summary>"granted" or "revoked".</summary>
    public string Action { get; set; } = "";
    public string Source { get; set; } = "";
    public string? ConsentVersion { get; set; }
    public DateTime At { get; set; }
}

/// <summary>
/// One anonymous play of "טעימה מהפורטל" (the free taste at /demo). The browser holds only a random token in an HttpOnly
/// cookie; its hash is the key here, so a session can be read or changed only by the browser that started it. Holds no
/// personal details. Completion is decided here (the code is checked on the server), never by the browser.
/// </summary>
public class DemoSession
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    /// <summary>The last request of this session (refreshing, examining, a code): "abandoned" is computed from it.</summary>
    public DateTime LastSeenAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    /// <summary>The objects examined at least once, one bit each (DemoService.ItemBit).</summary>
    public int InspectedMask { get; set; }
    public int HintsUsed { get; set; }
    public int CodeAttempts { get; set; }
    /// <summary>Wrong codes in a row; after a few the keypad rests for a short while (CooldownUntil).</summary>
    public int WrongStreak { get; set; }
    public DateTime? CooldownUntil { get; set; }
    /// <summary>"desktop", "mobile" or "tablet" as the browser reported it (display only).</summary>
    public string Device { get; set; } = "";
    /// <summary>The A/B variant, fixed for the whole session.</summary>
    public string Variant { get; set; } = "A";
    /// <summary>The personal link of the visit (the server-side referral session), copied when the session started.</summary>
    public Guid? ReferralLinkId { get; set; }
    /// <summary>The last thing that happened (an event type), to see where players stop.</summary>
    public string LastEvent { get; set; } = "";
    public DateTime? OfferViewedAt { get; set; }
    public DateTime? ProductClickedAt { get; set; }
    public string? ProductClickedId { get; set; }
    public DateTime? CheckoutStartedAt { get; set; }
    /// <summary>Set only when the provider verified the payment of an order that started from this session.</summary>
    public DateTime? PurchasedAt { get; set; }
    public Guid? OrderId { get; set; }
    /// <summary>
    /// The explicit marketing consent given to get the coupon of the finished taste: the address typed and approved, when, and
    /// the wording's version (the source is this session). Kept apart from the coupon; the mailing list itself is MarketingConsents.
    /// </summary>
    public string? ConsentEmail { get; set; }
    public DateTime? MarketingConsentAt { get; set; }
    public string? ConsentVersion { get; set; }
}

/// <summary>One step of the taste's funnel (demo_impression, demo_started, demo_completed, ...). Small and anonymous.</summary>
public class DemoEvent
{
    public long Id { get; set; }
    /// <summary>Null for events before a session exists (an impression, a click on the home page).</summary>
    public Guid? SessionId { get; set; }
    public string Type { get; set; } = "";
    public DateTime At { get; set; }
    public string? ProductId { get; set; }
    /// <summary>A number belonging to the event: the hint number, the attempt number, seconds to complete.</summary>
    public int? Value { get; set; }
    public string? Device { get; set; }
    public string? Variant { get; set; }
    public Guid? ReferralLinkId { get; set; }
}

// ---- the treasure chest ("תיבת האוצר"): one draw per paid order ----

/// <summary>
/// One version of the treasure settings. A version is never changed after it is saved: every admin save adds a new one
/// and makes it the active one, so each draw points at exactly the settings it was drawn with.
/// </summary>
public class TreasureConfig
{
    public int Id { get; set; }
    /// <summary>Exactly one version is active (a unique partial index).</summary>
    public bool IsActive { get; set; }
    /// <summary>Whether paid orders take part at all.</summary>
    public bool Enabled { get; set; }
    /// <summary>The prize given when the drawn one cannot be given (its limit, its budget, or no gift game left for the buyer).</summary>
    public string FallbackKey { get; set; } = "none";
    /// <summary>The prizes (a JSON list of TreasurePrize), so a new kind of prize needs no new column.</summary>
    public string PrizesJson { get; set; } = "[]";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum TreasureWinStatus { NoPrize = 0, Coupon = 1, Gift = 2, Revoked = 3 }

/// <summary>The one draw of a paid order (unique per order): what was drawn, what was given, and the settings it used.</summary>
public class TreasureWin
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public int ConfigId { get; set; }
    /// <summary>The prize the weights picked.</summary>
    public string DrawnKey { get; set; } = "";
    /// <summary>The prize actually given (the fallback's key when the drawn one could not be given).</summary>
    public string PrizeKey { get; set; } = "";
    public string PrizeKind { get; set; } = "none";
    public bool IsFallback { get; set; }
    /// <summary>Why the fallback was used: "limit", "budget", "inactive" or "no-gift-game".</summary>
    public string? FallbackReason { get; set; }
    /// <summary>The given prize exactly as it was configured at the draw.</summary>
    public string PrizeSnapshotJson { get; set; } = "{}";
    /// <summary>The random number (0-9999) behind the draw, for audit.</summary>
    public int Roll { get; set; }
    public TreasureWinStatus Status { get; set; }
    public Guid? CouponId { get; set; }
    public Guid? EntitlementId { get; set; }
    public string? GiftProductId { get; set; }
    /// <summary>The address the prize belongs to (lower-cased): the order's, or the one given when the chest was opened.</summary>
    public string? Email { get; set; }
    /// <summary>What the prize may cost: the gift's catalog price, or the coupon's largest possible discount.</summary>
    public decimal CostIls { get; set; }
    public bool IsTest { get; set; }
    /// <summary>When the buyer opened the chest; until then the prize waits on the order page.</summary>
    public DateTime? RevealedAt { get; set; }
    public DateTime? EmailSentAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>A game the admin made available as a treasure gift.</summary>
public class TreasureGiftProduct
{
    public string ProductId { get; set; } = "";
    public string AddedBy { get; set; } = "";
    public DateTime AddedAt { get; set; }
}

/// <summary>
/// A personal letter between the two players of "הצופן הזוגי". The text is sealed (AES-256-GCM, bound to the letter, room
/// and sender) and is read only by its recipient — or, in a one-player game, by its writer, who kept it for themself.
/// Saved ≠ delivered ≠ opened: three separate moments.
/// </summary>
public class PersonalLetter
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public int Round { get; set; }
    public Guid SenderPlayerId { get; set; }
    /// <summary>The other player of the game, set by the server; null when the writer played alone and kept the letter.</summary>
    public Guid? RecipientPlayerId { get; set; }
    public string BodySealed { get; set; } = "";
    /// <summary>The writer's tab's id for this letter: the same id sent twice (a double click) finds the saved letter.</summary>
    public string ClientLetterId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    /// <summary>When the recipient's screen first received it (live, or when they came back).</summary>
    public DateTime? DeliveredAt { get; set; }
    public DateTime? OpenedAt { get; set; }
}

/// <summary>
/// One "סודות הפורטל" mailing: its editable content (NewsletterContent as JSON) and where its sending stands.
/// The content is locked once sending starts, so every recipient gets the same mailing.
/// </summary>
public class NewsletterIssue
{
    public Guid Id { get; set; }
    /// <summary>The admin's own name for it (not shown to recipients).</summary>
    public string Name { get; set; } = "";
    public string ContentJson { get; set; } = "{}";
    /// <summary>"draft", "sending", "paused" or "sent".</summary>
    public string Status { get; set; } = "draft";
    public string? StatusNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>The last test send that went out after the last change; sending to the list needs one.</summary>
    public DateTime? TestedAt { get; set; }
    public DateTime? SendStartedAt { get; set; }
    public DateTime? SendFinishedAt { get; set; }
}

/// <summary>
/// One recipient of one mailing. Written before the send ("sending"), so an address is never mailed twice for the same
/// mailing; "sent", "failed" (may be tried again) or "uncertain" (may have gone out: never retried automatically).
/// </summary>
public class NewsletterDelivery
{
    public long Id { get; set; }
    public Guid IssueId { get; set; }
    public string Email { get; set; } = "";
    public string Status { get; set; } = "sending";
    public string? ProviderMessageId { get; set; }
    public string? Error { get; set; }
    public DateTime At { get; set; }
}

/// <summary>
/// One link of one mailing ("the game button", "the main button"...): its slot in the tracked address, its kind and
/// where it leads. Written by the server from the saved mailing, so a click can only ever reach a destination listed
/// here — never an address taken from the browser. A personal link ("game", "site") is resolved at click time to the
/// recipient's own personal link.
/// </summary>
public class NewsletterLink
{
    public Guid Id { get; set; }
    public Guid IssueId { get; set; }
    /// <summary>1..n within the mailing; the last part of the tracked address.</summary>
    public int Slot { get; set; }
    /// <summary>Where it sits in the email: "game", "site", "cta", "home" (more kinds can be added).</summary>
    public string Kind { get; set; } = "";
    /// <summary>What it leads to, for the statistics filters: "game", "catalog" or "other".</summary>
    public string Category { get; set; } = "other";
    public string Label { get; set; } = "";
    /// <summary>A site path ("/games/x") or an https address; "personal:game" / "personal:site" for the personal links.</summary>
    public string Destination { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// The tracking key of one email: random, stored only as a hash, and naming no address. A real email has its
/// delivery; a test email (IsTest) names the test address, and its clicks never count in the statistics.
/// </summary>
public class NewsletterTracker
{
    public Guid Id { get; set; }
    public Guid IssueId { get; set; }
    public long? DeliveryId { get; set; }
    public bool IsTest { get; set; }
    /// <summary>Only for a test email (its personal links are the test address's own).</summary>
    public string? TestEmail { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// One click on a link of a mailing. No IP address is kept; the browser name is kept (cut short) only to tell people
/// from mail-security scanners, which open every link by themselves (IsAutomated, with the reason).
/// </summary>
public class NewsletterClickEvent
{
    public long Id { get; set; }
    public Guid IssueId { get; set; }
    public Guid TrackerId { get; set; }
    public long? DeliveryId { get; set; }
    public Guid LinkId { get; set; }
    public DateTime ClickedAt { get; set; }
    public string? UserAgent { get; set; }
    public bool IsTest { get; set; }
    public bool IsAutomated { get; set; }
    /// <summary>"agent", "head", "prefetch", "too-fast" or "burst".</summary>
    public string? AutomatedReason { get; set; }
    /// <summary>Hash of the purchase-attribution key placed in the browser by this click (human, real clicks only).</summary>
    public string? AttributionHash { get; set; }
}

/// <summary>
/// One loading of the invisible picture of an email: an estimate that the email was opened. Only the first load and at
/// most a few more per email are kept. No IP address; the browser name (cut short) only marks mail scanners and the
/// picture loaded right on arrival (IsAutomated, with the reason).
/// </summary>
/// <summary>
/// One gift game the admin gave a link owner in the "3 purchases = a game of your choice" promo. The admin gives the game
/// by hand; this row only records that it was given, so the same earned gift is never given twice.
/// </summary>
public class ReferralGift
{
    public Guid Id { get; set; }
    public Guid ReferralLinkId { get; set; }
    /// <summary>1, 2, 3… for each link; unique with the link, so one earned gift can never be marked as given twice.</summary>
    public int Sequence { get; set; }
    public DateTime GivenAt { get; set; }
    public string GivenBy { get; set; } = "";
    /// <summary>An optional short note by the admin (which game was given).</summary>
    public string Note { get; set; } = "";
}

/// <summary>
/// A picture uploaded in the admin area for the mailings (an ad banner, a riddle). Kept in the database because the
/// server's disk does not survive a deploy; served to everyone at /media/mail/{Id}.jpg|png and never changed afterwards,
/// so an email already sent always shows the same picture.
/// </summary>
public class NewsletterImage
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>"image/jpeg" or "image/png".</summary>
    public string ContentType { get; set; } = "";
    public byte[] Data { get; set; } = [];
    public int Bytes { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}

public class NewsletterOpenEvent
{
    public long Id { get; set; }
    public Guid IssueId { get; set; }
    public Guid TrackerId { get; set; }
    public long? DeliveryId { get; set; }
    public DateTime OpenedAt { get; set; }
    public string? UserAgent { get; set; }
    public bool IsTest { get; set; }
    public bool IsAutomated { get; set; }
    /// <summary>"agent", "head", "prefetch" or "too-fast".</summary>
    public string? AutomatedReason { get; set; }
}

/// <summary>
/// An order whose checkout started in a browser that clicked a link of a mailing within the attribution window. Written
/// beside the order (the order and its payment are untouched); one per order at most.
/// </summary>
public class NewsletterOrderAttribution
{
    public Guid OrderId { get; set; }
    public Guid IssueId { get; set; }
    public long ClickId { get; set; }
    public long? DeliveryId { get; set; }
    public DateTime ClickedAt { get; set; }
    public DateTime AttributedAt { get; set; }
}
