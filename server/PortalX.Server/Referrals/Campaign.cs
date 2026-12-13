using System.Text;
using System.Text.Json;
using PortalX.Server.Content;
using PortalX.Server.Domain;
using PortalX.Server.Mail;
using static System.Net.WebUtility;

namespace PortalX.Server.Referrals;

/// <summary>
/// The "friend brings a friend" campaign: its texts and draw date live in Content/campaign.he.json, so they can be changed
/// without touching code. It only shows a message and counts qualifying buyers for the admin — it pays nothing.
/// </summary>
public sealed class CampaignContent
{
    public bool Enabled { get; init; }
    public string Title { get; init; } = "";
    public string Prize { get; init; } = "";
    public string Lead { get; init; } = "";
    public string Body { get; init; } = "";
    public string DrawLabel { get; init; } = "";
    public string DrawDate { get; init; } = "";
    /// <summary>
    /// The exact moment of the draw (with its Israel offset), for the countdown on the site; null = no countdown. The site
    /// counts down to it from the server's clock, so a device with a wrong clock still shows the right time left.
    /// </summary>
    public DateTimeOffset? DrawAt { get; init; }
    public string ButtonLabel { get; init; } = "";
    public string PopupTitle { get; init; } = "";
    public string PopupBody { get; init; } = "";
    public string PopupCreateLabel { get; init; } = "";
    public string PopupLaterLabel { get; init; } = "";
    /// <summary>The "3 purchases = a game of your choice" promo that follows the draw (its own block in the file).</summary>
    public GiftPromo Gift { get; init; } = new();

    /// <summary>
    /// The message the site and the emails show now: the draw while it is switched on, otherwise the gift promo while it is
    /// on, otherwise none ("raffle", "gift" or null).
    /// </summary>
    public string? Showing => Enabled ? "raffle" : Gift.IsOn ? "gift" : null;

    /// <summary>The banner inside the results and personal-link emails: the draw's or the gift promo's, or none.</summary>
    public string BannerHtml(string siteUrl) => Showing switch { "raffle" => EmailHtml(siteUrl), "gift" => Gift.EmailHtml(siteUrl), _ => "" };
    public string BannerText(string siteUrl) => Showing switch { "raffle" => EmailText(siteUrl), "gift" => Gift.EmailText(siteUrl), _ => "" };

    public static CampaignContent LoadDefault()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Content", "campaign.he.json");
        return File.Exists(file)
            ? JsonSerializer.Deserialize<CampaignContent>(File.ReadAllText(file), ScenarioCatalog.JsonOptions) ?? new CampaignContent()
            : new CampaignContent();
    }

    /// <summary>
    /// Whether an order gives its link's owner a draw ticket: a real, verified payment through the link that is still paid
    /// (not refunded, cancelled or failed), not a test payment and not the owner's own purchase — the same rules as the
    /// link's numbers. One ticket per such order, so the same buyer buying again earns another one.
    /// </summary>
    public static bool IsTicket(Order o) => ReferralAdmin.Counts(o) && o.Status == OrderStatus.Paid;

    /// <summary>
    /// The draw tickets of a link: one per qualifying purchase, each tied to its order. They are read from the orders
    /// themselves, so a payment notification that arrives twice (the order is paid once) never makes a second ticket.
    /// </summary>
    public static List<Order> Tickets(IEnumerable<Order> linkOrders) => linkOrders.Where(IsTicket).OrderBy(o => o.PaidAt).ThenBy(o => o.Number).ToList();

    /// <summary>
    /// The banner inside an email: a table with inline styles (no script, no background image, works with images off),
    /// at most 600px wide, right-to-left. The button leads to the personal-link page of the site.
    /// </summary>
    public string EmailHtml(string siteUrl)
    {
        string E(string s) => HtmlEncode(s);
        const string font = "Arial,'Segoe UI',Helvetica,sans-serif";
        var url = siteUrl.TrimEnd('/') + "/share";
        var title = E(Title).Replace(E(Prize), $"<span style=\"color:#f6d78d;white-space:nowrap;\">{E(Prize)}</span>");
        return $"""
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:18px 0 6px;max-width:600px;">
<tr><td align="center" style="background:#0a1230;border:2px solid #e0b95c;border-radius:16px;padding:22px 18px;font-family:{font};color:#ffffff;text-align:center;" dir="rtl">
  <div style="font-size:13px;letter-spacing:3px;color:#e0b95c;font-weight:bold;" dir="ltr">&#9673; PORTAL X &#9673;</div>
  <div style="margin:8px 0 6px;font-size:22px;line-height:1.35;font-weight:bold;color:#ffffff;">{title}</div>
  <div style="margin:4px 0 10px;font-size:46px;line-height:1.1;font-weight:bold;color:#f6d78d;" dir="rtl">{E(Prize)}</div>
  <div style="margin:0 0 4px;font-size:16px;line-height:1.6;font-weight:bold;color:#f6d78d;">{E(Lead)}</div>
  <div style="margin:0 0 12px;font-size:15px;line-height:1.7;color:#e8ecfb;">{E(Body)}</div>
  <div style="margin:0 0 16px;font-size:14px;line-height:1.6;color:#c9d2ee;">{E(DrawLabel)}: <b style="color:#ffffff;">{E(DrawDate)}</b></div>
  <table role="presentation" cellpadding="0" cellspacing="0" border="0" align="center"><tr><td align="center" style="border-radius:999px;background:#e0b95c;">
    <a href="{E(url)}" style="display:inline-block;padding:12px 28px;font-family:{font};font-size:16px;font-weight:bold;color:#2a1606;text-decoration:none;border-radius:999px;">{E(ButtonLabel)}</a>
  </td></tr></table>
</td></tr>
</table>
""";
    }

    /// <summary>The same message in the plain text twin of the email.</summary>
    public string EmailText(string siteUrl)
    {
        var t = new StringBuilder();
        t.AppendLine("— " + Title + " —");
        t.AppendLine(Lead);
        t.AppendLine(Body);
        t.AppendLine($"{DrawLabel}: {DrawDate}");
        t.AppendLine($"{ButtonLabel}: {siteUrl.TrimEnd('/')}/share");
        return t.ToString();
    }

    /// <summary>Whether the draw is still ahead: switched on and its moment not yet passed (no moment = until switched off).</summary>
    public bool IsOpen(DateTimeOffset now) => Enabled && !string.IsNullOrWhiteSpace(Prize) && (DrawAt == null || DrawAt > now);

    /// <summary>When the draw is, in words: its date and, when its moment is known, the hour as written in the file.</summary>
    public string DrawWhen() => DrawAt is { } at ? $"{DrawDate} בשעה {at:HH:mm}" : DrawDate;

    /// <summary>What the site shows (banner and popup).</summary>
    public object Public() => new
    {
        enabled = Enabled, title = Title, prize = Prize, lead = Lead, body = Body, drawLabel = DrawLabel, drawDate = DrawDate,
        buttonLabel = ButtonLabel, popupTitle = PopupTitle, popupBody = PopupBody, popupCreateLabel = PopupCreateLabel,
        popupLaterLabel = PopupLaterLabel, drawAt = DrawAt, serverNow = DateTimeOffset.UtcNow,
        showing = Showing,
        gift = Gift.IsOn ? new
        {
            every = Gift.Every, title = Gift.Title, prize = Gift.Prize, lead = Gift.Lead, body = Gift.Body, buttonLabel = Gift.ButtonLabel,
            popupTitle = Gift.PopupTitle, popupBody = Gift.PopupBody, popupCreateLabel = Gift.PopupCreateLabel, popupLaterLabel = Gift.PopupLaterLabel,
        } : null,
    };
}

/// <summary>
/// "Every 3 purchases through your personal link = a game of your choice as a gift". The site and the emails only show the
/// message; the admin gives each game by hand and marks it in the draw tab. A purchase counts when it would earn a draw
/// ticket (really paid and still paid, not a test, not the owner's own) and was paid from <see cref="StartsAt"/> on.
/// </summary>
public sealed class GiftPromo
{
    public bool Enabled { get; init; }
    /// <summary>How many counted purchases earn one gift (3): 3 = one gift, 6 = two, and so on.</summary>
    public int Every { get; init; } = 3;
    /// <summary>Purchases paid from this moment on count (null = all of them).</summary>
    public DateTimeOffset? StartsAt { get; init; }
    public string Title { get; init; } = "";
    public string Prize { get; init; } = "";
    public string Lead { get; init; } = "";
    public string Body { get; init; } = "";
    public string ButtonLabel { get; init; } = "";
    public string PopupTitle { get; init; } = "";
    public string PopupBody { get; init; } = "";
    public string PopupCreateLabel { get; init; } = "";
    public string PopupLaterLabel { get; init; } = "";

    public bool IsOn => Enabled && Every > 0 && !string.IsNullOrWhiteSpace(Title);

    /// <summary>Whether an order counts toward its link's gifts.</summary>
    public bool Counts(Order o) => CampaignContent.IsTicket(o) && (StartsAt is not { } from || o.PaidAt >= from.UtcDateTime);

    /// <summary>The gifts a number of counted purchases earns: one for every full <see cref="Every"/>.</summary>
    public int Earned(int purchases) => Every > 0 ? purchases / Every : 0;

    /// <summary>The banner inside an email (same frame as the draw's: a table with inline styles, right-to-left, max 600px).</summary>
    public string EmailHtml(string siteUrl)
    {
        string E(string s) => HtmlEncode(s);
        const string font = "Arial,'Segoe UI',Helvetica,sans-serif";
        var url = siteUrl.TrimEnd('/') + "/share";
        return $"""
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:18px 0 6px;max-width:600px;">
<tr><td align="center" style="background:#0a1230;border:2px solid #e0b95c;border-radius:16px;padding:22px 18px;font-family:{font};color:#ffffff;text-align:center;" dir="rtl">
  <div style="font-size:13px;letter-spacing:3px;color:#e0b95c;font-weight:bold;" dir="ltr">&#9673; PORTAL X &#9673;</div>
  <div style="margin:8px 0 6px;font-size:22px;line-height:1.35;font-weight:bold;color:#ffffff;">{E(Title)}</div>
  <div style="margin:4px 0 10px;font-size:30px;line-height:1.2;font-weight:bold;color:#f6d78d;">&#127873; {E(Prize)}</div>
  <div style="margin:0 0 4px;font-size:16px;line-height:1.6;font-weight:bold;color:#f6d78d;">{E(Lead)}</div>
  <div style="margin:0 0 16px;font-size:15px;line-height:1.7;color:#e8ecfb;">{E(Body)}</div>
  <table role="presentation" cellpadding="0" cellspacing="0" border="0" align="center"><tr><td align="center" style="border-radius:999px;background:#e0b95c;">
    <a href="{E(url)}" style="display:inline-block;padding:12px 28px;font-family:{font};font-size:16px;font-weight:bold;color:#2a1606;text-decoration:none;border-radius:999px;">{E(ButtonLabel)}</a>
  </td></tr></table>
</td></tr>
</table>
""";
    }

    public string EmailText(string siteUrl)
    {
        var t = new StringBuilder();
        t.AppendLine("— " + Title + " —");
        t.AppendLine(Lead);
        t.AppendLine(Body);
        t.AppendLine($"{ButtonLabel}: {siteUrl.TrimEnd('/')}/share");
        return t.ToString();
    }
}
