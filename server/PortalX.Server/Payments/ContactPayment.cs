using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PortalX.Server.Data;
using PortalX.Server.Domain;
using PortalX.Server.Mail;

namespace PortalX.Server.Payments;

/// <summary>
/// How new orders are paid, chosen by the admin: through the configured provider (SUMIT), or "contact" — the buyer
/// leaves details, the request reaches the site's inbox and the admin arranges the payment (Bit, bank transfer...).
/// Orders already opened at SUMIT keep being checked there whatever the mode is.
/// </summary>
public sealed class PaymentModeService(PortalDbContext db)
{
    public const string Key = "payment-mode";
    public const string Provider = "provider";
    public const string Contact = "contact";

    /// <summary>Without a saved choice the site works as it always did: through the provider.</summary>
    public async Task<bool> IsContactAsync() =>
        await db.SiteSettings.AsNoTracking().Where(s => s.Key == Key).Select(s => s.Value).FirstOrDefaultAsync() == Contact;

    /// <summary>Saves the choice with its log entry. The caller has checked the value.</summary>
    public async Task SetAsync(string mode, string admin)
    {
        var now = DateTime.UtcNow;
        var row = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == Key);
        if (row == null) db.SiteSettings.Add(row = new SiteSetting { Key = Key });
        var before = row.Value;
        row.Value = mode;
        row.UpdatedAt = now;
        row.UpdatedBy = admin;
        db.AdminAuditLog.Add(new AdminAuditLog
        {
            AdminName = admin, Action = "payment-mode-changed", TargetType = "setting", TargetId = Key,
            DetailsJson = System.Text.Json.JsonSerializer.Serialize(new { before = before.Length == 0 ? Provider : before, after = mode }), CreatedAt = now,
        });
        await db.SaveChangesAsync();
    }
}

/// <summary>
/// The "provider" of orders paid outside the site. It has no payment page and no notifications: only the admin,
/// after receiving the money, marks such an order as paid.
/// </summary>
public sealed class ManualPaymentProvider : IPaymentProvider
{
    public const string ProviderName = "manual";
    public static readonly ManualPaymentProvider Instance = new();

    public string Name => ProviderName;
    public bool IsTest => false;
    /// <summary>How long a limited coupon stays held for the buyer while the payment is arranged.</summary>
    public TimeSpan? CheckoutLifetime => TimeSpan.FromDays(7);
    public string NewSessionId() => "man_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    public Task<CheckoutSession> CreateCheckoutAsync(Order order) => Task.FromResult(new CheckoutSession(order.ProviderSessionId!, $"/checkout/{order.Id}"));
    public PaymentNotification ParseWebhook(string body, IHeaderDictionary headers) => throw new InvalidWebhookException("bad signature");
}

/// <param name="Website">A hidden field people never see: a value here means a bot filled the form.</param>
public sealed record PaymentRequest(string? Name, string? Email, string? Phone, string? Method, string? Message, string? Website = null);

/// <summary>The buyer's payment request: one email to the site's contact address with the order's details, the buyer as Reply-To.</summary>
public static class ContactPaymentEndpoints
{
    public const int PhoneMax = 30;
    /// <summary>How the buyer prefers to pay: the only accepted choices, with their names in the email.</summary>
    public static readonly IReadOnlyDictionary<string, string> Methods = new Dictionary<string, string>
    {
        ["card"] = "אשראי", ["bit"] = "ביט", ["transfer"] = "העברה בנקאית", ["other"] = "אחר",
    };
    public const string Sent = "הפנייה נשלחה. ניצור אתכם קשר עם פרטי התשלום.";

    public static void MapContactPaymentEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/orders/{id:guid}/payment-request", async (Guid id, PaymentRequest body, HttpRequest http, PurchaseService purchases,
            PortalDbContext db, SiteOptions site, IEmailSender sender, ILoggerFactory log) =>
        {
            if (await purchases.FindOrderAsync(id, http.Headers[PurchaseEndpoints.OrderKeyHeader]) is not { } order)
                return Results.NotFound(new ApiError("no-order", "ההזמנה לא נמצאה."));
            if (order.Provider != ManualPaymentProvider.ProviderName || order.Status != OrderStatus.Pending)
                return Results.Json(new ApiError("not-waiting", "ההזמנה הזאת אינה ממתינה לתיאום תשלום."), statusCode: 409);

            var name = ContactEndpoints.Clean(body.Name);
            var email = ResultsEmailService.NormalizeEmail(body.Email);
            var phone = ContactEndpoints.Clean(body.Phone);
            var message = body.Message?.Replace("\r\n", "\n").Trim() ?? "";
            if (name.Length < 2 || name.Length > ContactEndpoints.NameMax) return ContactEndpoints.Bad("name", $"נא לכתוב שם (עד {ContactEndpoints.NameMax} תווים).");
            if (email == null) return ContactEndpoints.Bad("email", "כתובת המייל אינה תקינה.");
            if (phone.Length > PhoneMax) return ContactEndpoints.Bad("phone", "מספר הטלפון ארוך מדי.");
            if (!Methods.TryGetValue(body.Method ?? "", out var method)) return ContactEndpoints.Bad("method", "נא לבחור אופן תשלום מועדף.");
            if (message.Length > ContactEndpoints.MessageMax) return ContactEndpoints.Bad("message", $"ההודעה ארוכה מדי (עד {ContactEndpoints.MessageMax} תווים).");
            if (!string.IsNullOrWhiteSpace(body.Website)) return Results.Ok(new { ok = true, message = Sent });

            // the order is in the admin's list either way, so the buyer's address is kept with it even if the email fails
            if (order.Email == null)
                await db.Orders.Where(o => o.Id == id && o.Email == null).ExecuteUpdateAsync(s => s.SetProperty(o => o.Email, email));

            var direct = $"אפשר לכתוב לנו ישירות לכתובת {site.ContactEmail} ולציין הזמנה מספר {order.Number}.";
            if (!await sender.IsAvailableAsync())
                return Results.Json(new ApiError("unavailable", "שליחת הפנייה אינה זמינה כרגע. " + direct), statusCode: 503);
            try
            {
                var details = $"""
                    הזמנה: {order.Number}
                    משחק: {order.ProductName}
                    סכום לתשלום: {order.PriceSnapshot:0.##} ₪
                    קופון: {(order.CouponCode is { } c ? $"{c} (הנחה {order.DiscountAmount:0.##} ₪)" : "ללא")}
                    אופן תשלום מועדף: {method}
                    טלפון: {(phone.Length > 0 ? phone : "לא נמסר")}

                    {(message.Length > 0 ? "הודעה מהלקוח:\n" + message + "\n\n" : "")}אחרי קבלת התשלום: ניהול ← רכישות ← „סימון כשולם” בהזמנה {order.Number}. המשחק ייפתח ויופיע קוד לשליחה ללקוח.
                    """.Replace("\r\n", "\n");
                await sender.SendAsync(ContactEndpoints.Build(site.ContactEmail, name, email, details,
                    $"בקשת תשלום — הזמנה {order.Number} — {name}", "בקשת תשלום חדשה באתר PORTAL X"));
                return Results.Ok(new { ok = true, message = Sent });
            }
            catch (EmailSendException ex)
            {
                log.CreateLogger("Contact").LogWarning("Payment request of order {Number} not sent ({Code})", order.Number, ex.Code);
                return Results.Json(new ApiError("send-failed", "לא הצלחנו לשלוח את הפנייה. נסו שוב בעוד כמה דקות. " + direct), statusCode: 502);
            }
        }).RequireRateLimiting("payment-request");
    }
}
