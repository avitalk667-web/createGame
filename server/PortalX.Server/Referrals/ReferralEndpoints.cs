using PortalX.Server.Admin;
using PortalX.Server.Mail;

namespace PortalX.Server.Referrals;

public sealed record ResendLinkRequest(string? Token);
public sealed record LinkStatusRequest(bool Active);
/// <summary>Sequence: the gift's number as the admin's screen saw it (1 for the first gift of the link).</summary>
public sealed record GiftRequest(int Sequence, string? Note = null);

public static class ReferralEndpoints
{
    public static void MapReferralEndpoints(this RouteGroupBuilder api)
    {
        // the "friend brings a friend" campaign texts for the site's banner and popup (from Content/campaign.he.json)
        api.MapGet("/campaign", (CampaignContent campaign) => Results.Ok(campaign.Public()));

        api.MapGet("/referrals/terms", () => Results.Ok(new
        {
            consentText = ReferralService.ConsentText, consentVersion = ReferralService.ConsentVersion, termsText = ReferralService.TermsText,
        }));

        // the form: the link is shown at once (no email check first) and mailed through the site's Gmail sender
        api.MapPost("/referrals", async (CreateLinkRequest req, HttpRequest http, ReferralService service, SiteOptions site) =>
        {
            var (reply, status) = await service.CreateAsync(req, MailEndpoints.SiteUrl(site, http));
            return Results.Json(reply, statusCode: status);
        }).RequireRateLimiting("referral");

        // "send the link again": the link is identified by its own token, and goes only to its own address
        api.MapPost("/referrals/resend", async (ResendLinkRequest req, HttpRequest http, ReferralService service, SiteOptions site) =>
        {
            var (reply, status) = await service.ResendAsync(req.Token, MailEndpoints.SiteUrl(site, http));
            return Results.Json(reply, statusCode: status);
        }).RequireRateLimiting("referral-resend");

        // "/my-link/{token}" (the share button of the "סודות הפורטל" mailing): the existing link, to copy. Only the address
        // of the link itself — no name, no email, no numbers — and opening it is not a visit through the link.
        api.MapGet("/referrals/link/{token}", async (string token, HttpRequest http, ReferralService service, SiteOptions site) =>
            await service.ActiveTokenAsync(token) is { } t
                ? Results.Ok(new { url = ReferralService.LinkUrl(new PortalX.Server.Domain.ReferralLink { Token = t }, MailEndpoints.SiteUrl(site, http)) })
                : Results.NotFound(new ApiError("not-found", "הקישור לא נמצא או שאינו פעיל.")))
            .RequireRateLimiting("referral-visit");
    }

    /// <summary>
    /// "/r/{token}": checks the link on the server, starts (or updates) this visit's referral session and goes to the home
    /// page, so the address bar no longer carries the token. An unknown or disabled link simply opens the site.
    /// "?to={product id}" (the personal game link of the "סודות הפורטל" mailing) lands on that game's page instead — only
    /// a product id of the shape a-z0-9-, so the link can never lead to another site.
    /// </summary>
    public static void MapReferralRedirect(this WebApplication app)
    {
        app.MapGet("/r/{token}", async (string token, string? to, HttpContext ctx, ReferralService service, ILoggerFactory logs) =>
        {
            var target = to != null && PortalX.Server.Newsletter.NewsletterContent.GameId().IsMatch(to) ? $"/games/{to}" : "/";
            try
            {
                var visit = await service.OpenVisitAsync(token, ctx.Request.Cookies[ReferralService.VisitCookie]);
                if (visit != null) ctx.Response.Cookies.Append(ReferralService.VisitCookie, visit, ReferralService.VisitCookieOptions(ctx.Request));
            }
            catch (Exception ex)
            {
                // the link must always open the site, even when the database is not ready
                logs.CreateLogger("Referrals").LogWarning("Referral visit not recorded ({Type})", ex.GetType().Name);
            }
            ctx.Response.Headers.CacheControl = "no-store";
            return Results.Redirect(target);
        }).RequireRateLimiting("referral-visit");
    }

    /// <summary>Admin only (inside the secured admin group).</summary>
    public static void MapAdminReferrals(this RouteGroupBuilder secured)
    {
        secured.MapGet("/referrals", async (HttpRequest r, ReferralAdmin admin, SiteOptions site) =>
        {
            var (rows, summary) = await admin.ListAsync(ReferralFilter.Parse(r), MailEndpoints.SiteUrl(site, r));
            return Results.Ok(new { summary, rows });
        });

        secured.MapGet("/referrals.csv", async (HttpRequest r, HttpContext ctx, ReferralAdmin admin, AdminService s, SiteOptions site) =>
        {
            var f = ReferralFilter.Parse(r);
            var bytes = await admin.CsvAsync(f, MailEndpoints.SiteUrl(site, r));
            // the audit keeps the filters, never the searched text
            await s.AuditAsync(AdminAuth.Name(ctx.User), "referrals-exported", null, null,
                new { f.Status, f.Game, f.CreatedFrom, f.CreatedTo, f.PaidFrom, f.PaidTo, f.MinPurchases, f.MinNet, searched = f.Search != null });
            return Results.File(bytes, "text/csv; charset=utf-8", $"portalx-personal-links-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        });

        // the draw: how many tickets each link owner has (admin only; never shown on the public site)
        secured.MapGet("/draw", async (ReferralAdmin admin) => Results.Ok(await admin.DrawAsync()));

        // the "3 purchases = a game" promo, inside the draw tab: mark the next earned gift as given, or take back the last one
        secured.MapPost("/draw/gifts/{id:guid}/give", async (Guid id, GiftRequest req, HttpContext ctx, ReferralAdmin admin, AdminService s) =>
        {
            var name = AdminAuth.Name(ctx.User);
            var result = await admin.GiveGiftAsync(id, req.Sequence, name, req.Note);
            if (result == "ok") await s.AuditAsync(name, "referral-gift-given", "referral", id.ToString(), new { req.Sequence });
            return GiftResult(result);
        });
        secured.MapPost("/draw/gifts/{id:guid}/undo", async (Guid id, GiftRequest req, HttpContext ctx, ReferralAdmin admin, AdminService s) =>
        {
            var result = await admin.UndoGiftAsync(id, req.Sequence);
            if (result == "ok") await s.AuditAsync(AdminAuth.Name(ctx.User), "referral-gift-undone", "referral", id.ToString(), new { req.Sequence });
            return GiftResult(result);
        });

        secured.MapGet("/referrals/{id:guid}", async (Guid id, HttpRequest r, ReferralAdmin admin, SiteOptions site) =>
            await admin.DetailsAsync(id, MailEndpoints.SiteUrl(site, r)) is { } d ? Results.Ok(d) : Results.NotFound(new ApiError("no-link", "הקישור לא נמצא.")));

        secured.MapPost("/referrals/{id:guid}/status", async (Guid id, LinkStatusRequest req, HttpContext ctx, ReferralAdmin admin, AdminService s) =>
        {
            if (!await admin.SetStatusAsync(id, req.Active)) return Results.NotFound(new ApiError("no-link", "הקישור לא נמצא."));
            await s.AuditAsync(AdminAuth.Name(ctx.User), req.Active ? "referral-enabled" : "referral-disabled", "referral", id.ToString());
            return Results.Ok(new { ok = true });
        });
    }

    private static IResult GiftResult(string result) => result switch
    {
        "ok" => Results.Ok(new { ok = true }),
        "no-link" => Results.NotFound(new ApiError("no-link", "הקישור לא נמצא.")),
        "none-left" => Results.Json(new ApiError("none-left", "אין לבעל הקישור מתנה שמחכה למימוש."), statusCode: 409),
        _ => Results.Json(new ApiError("changed", "הנתונים השתנו בינתיים (אולי המתנה כבר סומנה). הרשימה רועננה — בדקו שוב."), statusCode: 409),
    };
}
