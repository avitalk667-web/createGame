using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PortalX.Server.Data;
using PortalX.Server.Domain;
using PortalX.Server.Mail;

namespace PortalX.Server.Referrals;

/// <summary>
/// Filters of the "personal links" admin tab. Two separate date ranges: when the link was created, and when its purchases
/// were paid (the purchase range limits which purchases are counted in the numbers).
/// </summary>
public sealed record ReferralFilter(string? Search, DateTime? CreatedFrom, DateTime? CreatedTo, DateTime? PaidFrom, DateTime? PaidTo,
    string? Game, int? MinPurchases, decimal? MinNet, string? Status)
{
    public static ReferralFilter Parse(HttpRequest r)
    {
        string? S(string k) => string.IsNullOrWhiteSpace(r.Query[k]) ? null : r.Query[k].ToString().Trim();
        static DateTime? D(string? s, bool end) => DateTime.TryParse(s, CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? (end && d.TimeOfDay == TimeSpan.Zero ? d.AddDays(1) : d) : null;
        return new ReferralFilter(S("search")?.ToLowerInvariant(), D(S("createdFrom"), false), D(S("createdTo"), true),
            D(S("paidFrom"), false), D(S("paidTo"), true), S("game"),
            int.TryParse(S("minPurchases"), out var n) ? n : null,
            decimal.TryParse(S("minNet"), NumberStyles.Number, CultureInfo.InvariantCulture, out var m) ? m : null, S("status"));
    }
}

/// <summary>Money of one currency: never added across currencies.</summary>
public sealed record MoneyTotals(string Currency, decimal Gross, decimal Refunds, decimal Net);

public sealed record GameCount(string ProductId, string Name, int Purchases);

public sealed record ReferralRow(
    Guid Id, string FirstName, string LastName, string Email, string Url, DateTime CreatedAt, string Status,
    int Purchases, int Refunded, IReadOnlyList<MoneyTotals> Money, IReadOnlyList<GameCount> Games,
    string? LastEmailStatus, DateTime? LastEmailAt, string Consent, int Visits = 0, int FreeGames = 0);

/// <summary>One person in the draw: the owner of a personal link and the tickets their link earned (one per qualifying purchase).</summary>
public sealed record DrawTicket(long OrderNumber, string ProductName, decimal Amount, string Currency, DateTime? PaidAt);
/// <summary>
/// One person in the draw tab. Tickets: one per qualifying purchase (the draw). Gift*: the "3 purchases = a game" promo —
/// purchases counted since it started, gifts earned (one per full 3), gifts the admin marked as given, and what is left.
/// </summary>
public sealed record DrawEntry(Guid LinkId, string FirstName, string LastName, string Email, string Status, int Tickets, IReadOnlyList<DrawTicket> TicketList,
    int GiftPurchases = 0, int GiftsEarned = 0, int GiftsGiven = 0, int GiftsLeft = 0, IReadOnlyList<GiftGiven>? GiftList = null);
public sealed record GiftGiven(int Sequence, DateTime GivenAt, string GivenBy, string Note);

/// <summary>
/// The admin's view of personal links. A purchase counts for a link only when: it came through the link (set at checkout),
/// it was really paid (a verified payment notification), it is not a test payment and not the owner's own purchase.
/// Gross = what was charged; refunds = what was really refunded; net = gross − refunds. Pending, failed and cancelled
/// orders are never revenue.
/// </summary>
public sealed class ReferralAdmin(PortalDbContext db, CampaignContent campaign)
{
    /// <summary>Whether an attributed order counts in the link's numbers.</summary>
    public static bool Counts(Order o) =>
        o.ReferralLinkId != null && o.PaidAt != null && o.Status is OrderStatus.Paid or OrderStatus.Refunded && !o.IsTest && o.ReferralExclusion == null;

    public static decimal RefundOf(Order o) => o.Status == OrderStatus.Refunded ? Math.Min(o.RefundedAmount ?? o.PriceSnapshot, o.PriceSnapshot) : 0;

    private static List<MoneyTotals> Money(IEnumerable<Order> orders) => orders.GroupBy(o => o.Currency).OrderBy(g => g.Key)
        .Select(g => new MoneyTotals(g.Key, g.Sum(o => o.PriceSnapshot), g.Sum(RefundOf), g.Sum(o => o.PriceSnapshot) - g.Sum(RefundOf))).ToList();

    public async Task<(List<ReferralRow> Rows, object Summary)> ListAsync(ReferralFilter f, string siteUrl)
    {
        var q = db.ReferralLinks.AsNoTracking().AsQueryable();
        if (f.CreatedFrom is { } cf) q = q.Where(l => l.CreatedAt >= cf);
        if (f.CreatedTo is { } ct) q = q.Where(l => l.CreatedAt < ct);
        if (f.Status == "active") q = q.Where(l => l.Status == ReferralLinkStatus.Active);
        if (f.Status == "disabled") q = q.Where(l => l.Status == ReferralLinkStatus.Disabled);
        var links = await q.OrderByDescending(l => l.CreatedAt).ToListAsync();
        if (f.Search != null)
            links = links.Where(l => l.Email.Contains(f.Search) || l.FirstName.ToLowerInvariant().Contains(f.Search) || l.LastName.ToLowerInvariant().Contains(f.Search)
                || (l.FirstName + " " + l.LastName).ToLowerInvariant().Contains(f.Search)).ToList();

        var ids = links.Select(l => l.Id).ToList();
        var orders = await db.Orders.AsNoTracking().Where(o => o.ReferralLinkId != null && ids.Contains(o.ReferralLinkId.Value)).ToListAsync();
        var counted = orders.Where(Counts)
            .Where(o => (f.PaidFrom == null || o.PaidAt >= f.PaidFrom) && (f.PaidTo == null || o.PaidAt < f.PaidTo)).ToList();
        var byLink = counted.GroupBy(o => o.ReferralLinkId!.Value).ToDictionary(g => g.Key, g => g.ToList());
        // entries through the link and free games really started from it, in the same date range as the purchases
        var visits = await VisitsAsync(ids, f.PaidFrom, f.PaidTo);
        var freeGames = await FreeGamesAsync(ids, f.PaidFrom, f.PaidTo);
        var consents = await db.MarketingConsents.AsNoTracking().Where(c => links.Select(l => l.Email).Contains(c.Email))
            .ToDictionaryAsync(c => c.Email, c => c.Status == ConsentStatus.Active ? "active" : c.Status == ConsentStatus.Revoked ? "revoked" : "pending");

        var rows = links.Select(l =>
        {
            var mine = byLink.GetValueOrDefault(l.Id) ?? [];
            var games = mine.GroupBy(o => o.ProductId).Select(g => new GameCount(g.Key, g.First().ProductName, g.Count())).OrderByDescending(g => g.Purchases).ToList();
            return new ReferralRow(l.Id, l.FirstName, l.LastName, l.Email, ReferralService.LinkUrl(l, siteUrl), l.CreatedAt,
                l.Status == ReferralLinkStatus.Active ? "active" : "disabled", mine.Count, mine.Count(o => o.Status == OrderStatus.Refunded),
                Money(mine), games, l.LastEmailStatus, l.LastEmailAt, consents.GetValueOrDefault(l.Email, "none"),
                visits.GetValueOrDefault(l.Id), freeGames.GetValueOrDefault(l.Id));
        });
        if (f.Game != null) rows = rows.Where(r => r.Games.Any(g => g.ProductId == f.Game));
        if (f.MinPurchases is { } minP) rows = rows.Where(r => r.Purchases >= minP);
        if (f.MinNet is { } minN) rows = rows.Where(r => r.Money.Sum(m => m.Net) >= minN);
        var list = rows.ToList();

        var shownIds = list.Select(r => r.Id).ToHashSet();
        var shownOrders = counted.Where(o => shownIds.Contains(o.ReferralLinkId!.Value)).ToList();
        var summary = new
        {
            links = list.Count,
            activeLinks = list.Count(r => r.Status == "active"),
            visits = list.Sum(r => r.Visits),
            freeGames = list.Sum(r => r.FreeGames),
            purchases = shownOrders.Count,
            refunded = shownOrders.Count(o => o.Status == OrderStatus.Refunded),
            money = Money(shownOrders),
        };
        return (list, summary);
    }

    public async Task<object?> DetailsAsync(Guid id, string siteUrl)
    {
        var l = await db.ReferralLinks.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (l == null) return null;
        var orders = await db.Orders.AsNoTracking().Where(o => o.ReferralLinkId == id).OrderByDescending(o => o.CreatedAt).ToListAsync();
        var counted = orders.Where(Counts).ToList();
        var consent = await db.MarketingConsents.AsNoTracking().FirstOrDefaultAsync(c => c.Email == l.Email);
        return new
        {
            l.Id, l.FirstName, l.LastName, l.Email, url = ReferralService.LinkUrl(l, siteUrl), l.CreatedAt,
            status = l.Status == ReferralLinkStatus.Active ? "active" : "disabled", l.DisabledAt,
            l.LastEmailStatus, l.LastEmailAt, l.EmailsSent,
            consent = consent == null ? "none" : consent.Status == ConsentStatus.Active ? "active" : consent.Status == ConsentStatus.Revoked ? "revoked" : "pending",
            consentAt = l.ConsentAt, consentRevokedAt = consent?.RevokedAt,
            purchases = counted.Count, money = Money(counted),
            visits = (await VisitsAsync([id], null, null)).GetValueOrDefault(id),
            freeGames = (await FreeGamesAsync([id], null, null)).GetValueOrDefault(id),
            drawTickets = CampaignContent.Tickets(orders).Count,
            // a commission plan is prepared but off: nothing is calculated or paid
            commission = new { mode = l.CommissionMode.ToString().ToLowerInvariant(), enabled = l.CommissionEnabled },
            // only what managing the links needs: no buyer details, no payment details
            orders = orders.Select(o => new
            {
                o.Id, o.Number, o.CreatedAt, o.PaidAt, o.ProductId, o.ProductName, amount = o.PriceSnapshot, o.Currency,
                status = o.Status.ToString().ToLowerInvariant(), o.IsTest, o.RefundedAt, refunded = RefundOf(o), o.ReferralAttributedAt,
                counted = Counts(o),
                excluded = o.IsTest ? "test" : o.ReferralExclusion ?? (o.PaidAt == null ? "not-paid" : null),
            }),
        };
    }

    public async Task<byte[]> CsvAsync(ReferralFilter f, string siteUrl)
    {
        static string Money(IReadOnlyList<MoneyTotals> m, Func<MoneyTotals, decimal> pick) => m.Count == 0 ? "0"
            : string.Join(" · ", m.Select(x => $"{pick(x).ToString("0.##", CultureInfo.InvariantCulture)} {x.Currency}"));
        var (rows, _) = await ListAsync(f, siteUrl);
        var sb = new StringBuilder("﻿");
        sb.AppendLine(string.Join(",", new[]
        {
            "שם פרטי", "שם משפחה", "מייל", "קישור אישי", "תאריך יצירה", "מספר רכישות", "מכירות ברוטו", "החזרים", "הכנסה נטו",
            "משחקים שנרכשו", "סטטוס", "הסכמה שיווקית", "מייל קישור אחרון", "כניסות דרך הקישור", "משחקים חינמיים שנפתחו",
        }.Select(CsvText.Cell)));
        foreach (var r in rows)
            sb.AppendLine(string.Join(",", new object?[]
            {
                r.FirstName, r.LastName, r.Email, r.Url, r.CreatedAt, r.Purchases, Money(r.Money, x => x.Gross), Money(r.Money, x => x.Refunds), Money(r.Money, x => x.Net),
                string.Join(" · ", r.Games.Select(g => $"{g.Name} ({g.Purchases})")), r.Status == "active" ? "פעיל" : "מושבת",
                r.Consent switch { "active" => "פעילה", "revoked" => "בוטלה", _ => "אין" }, r.LastEmailAt, r.Visits, r.FreeGames,
            }.Select(CsvText.Cell)));
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    /// <summary>Entries through each link (new visits, or a visit that switched to the link), optionally in a date range.</summary>
    public async Task<Dictionary<Guid, int>> VisitsAsync(IReadOnlyCollection<Guid> linkIds, DateTime? from, DateTime? to)
    {
        var q = db.ReferralClicks.AsNoTracking().Where(c => linkIds.Contains(c.ReferralLinkId));
        if (from is { } a) q = q.Where(c => c.At >= a);
        if (to is { } b) q = q.Where(c => c.At < b);
        return await q.GroupBy(c => c.ReferralLinkId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
    }

    /// <summary>
    /// Free games opened through each link and really played: counted once per game (its room), when the players first
    /// entered the game itself. Opening the page, the lobby alone, a refresh, a reconnect or a replay never add to it.
    /// </summary>
    public async Task<Dictionary<Guid, int>> FreeGamesAsync(IReadOnlyCollection<Guid> linkIds, DateTime? from, DateTime? to)
    {
        var q = db.Rooms.AsNoTracking().Where(r => r.AccessSource == "free-sample" && r.FirstStartedAt != null
            && r.ReferralLinkId != null && linkIds.Contains(r.ReferralLinkId.Value));
        if (from is { } a) q = q.Where(r => r.FirstStartedAt >= a);
        if (to is { } b) q = q.Where(r => r.FirstStartedAt < b);
        return await q.GroupBy(r => r.ReferralLinkId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
    }

    /// <summary>
    /// The draw (admin only): every link owner with their tickets — one per qualifying purchase through their link, each
    /// shown with the order it came from. Read from the orders at the moment of asking, so it always follows refunds.
    /// </summary>
    public async Task<object> DrawAsync()
    {
        var links = await db.ReferralLinks.AsNoTracking().ToListAsync();
        var orders = await db.Orders.AsNoTracking().Where(o => o.ReferralLinkId != null).ToListAsync();
        var gifts = (await db.ReferralGifts.AsNoTracking().ToListAsync()).ToLookup(g => g.ReferralLinkId);
        var byLink = orders.GroupBy(o => o.ReferralLinkId!.Value).ToDictionary(g => g.Key, g => CampaignContent.Tickets(g));
        var gift = campaign.Gift;
        var entries = links.Select(l =>
        {
            var tickets = byLink.GetValueOrDefault(l.Id) ?? [];
            var purchases = tickets.Count(gift.Counts);
            var given = gifts[l.Id].OrderBy(g => g.Sequence).Select(g => new GiftGiven(g.Sequence, g.GivenAt, g.GivenBy, g.Note)).ToList();
            var earned = gift.Earned(purchases);
            return new DrawEntry(l.Id, l.FirstName, l.LastName, l.Email, l.Status == ReferralLinkStatus.Active ? "active" : "disabled", tickets.Count,
                tickets.Select(o => new DrawTicket(o.Number, o.ProductName, o.PriceSnapshot, o.Currency, o.PaidAt)).ToList(),
                purchases, earned, given.Count, Math.Max(0, earned - given.Count), given);
        }).Where(e => e.Tickets > 0 || e.GiftsGiven > 0).OrderByDescending(e => e.Tickets).ThenBy(e => e.FirstName).ToList();
        return new
        {
            campaign = new { campaign.Enabled, campaign.Title, campaign.Prize, campaign.DrawDate, campaign.DrawAt },
            totalTickets = entries.Sum(e => e.Tickets),
            participants = entries.Count(e => e.Tickets > 0),
            gift = new
            {
                enabled = gift.IsOn, every = gift.Every, startsAt = gift.StartsAt, title = gift.Title,
                purchases = entries.Sum(e => e.GiftPurchases), earned = entries.Sum(e => e.GiftsEarned),
                given = entries.Sum(e => e.GiftsGiven), left = entries.Sum(e => e.GiftsLeft),
            },
            entries,
        };
    }

    /// <summary>
    /// Marks the next earned gift of a link as given. <paramref name="sequence"/> is the gift's number as the admin's
    /// screen saw it (given + 1): a screen that is out of date, a second click or a second admin gets "changed" instead of a
    /// second gift, and the unique (link, sequence) index stops two requests that arrive together.
    /// </summary>
    public async Task<string> GiveGiftAsync(Guid linkId, int sequence, string admin, string? note)
    {
        if (!await db.ReferralLinks.AnyAsync(l => l.Id == linkId)) return "no-link";
        var orders = await db.Orders.AsNoTracking().Where(o => o.ReferralLinkId == linkId).ToListAsync();
        var earned = campaign.Gift.Earned(CampaignContent.Tickets(orders).Count(campaign.Gift.Counts));
        var given = await db.ReferralGifts.CountAsync(g => g.ReferralLinkId == linkId);
        if (sequence != given + 1) return "changed";
        if (given >= earned) return "none-left";
        var text = (note ?? "").Trim();
        db.ReferralGifts.Add(new ReferralGift
        {
            Id = Guid.NewGuid(), ReferralLinkId = linkId, Sequence = sequence, GivenAt = DateTime.UtcNow,
            GivenBy = admin.Length > 64 ? admin[..64] : admin, Note = text.Length > 200 ? text[..200] : text,
        });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return "changed"; }
        return "ok";
    }

    /// <summary>Takes back the last gift marked for a link (a mistake); only the last one, and only by its number.</summary>
    public async Task<string> UndoGiftAsync(Guid linkId, int sequence)
    {
        var last = await db.ReferralGifts.Where(g => g.ReferralLinkId == linkId).OrderByDescending(g => g.Sequence).FirstOrDefaultAsync();
        if (last == null || last.Sequence != sequence) return "changed";
        db.ReferralGifts.Remove(last);
        await db.SaveChangesAsync();
        return "ok";
    }

    public async Task<bool> SetStatusAsync(Guid id, bool active)
    {
        var now = DateTime.UtcNow;
        return await db.ReferralLinks.Where(l => l.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(l => l.Status, active ? ReferralLinkStatus.Active : ReferralLinkStatus.Disabled)
            .SetProperty(l => l.DisabledAt, active ? null : now)
            .SetProperty(l => l.UpdatedAt, now)) > 0;
    }
}
