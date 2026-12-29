using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using PortalX.Server.Data;
using PortalX.Server.Domain;

namespace PortalX.Server.Content;

public sealed record GalleryImage(string Src, string Caption);

/// <summary>Default catalog rows from Content/products.he.json.</summary>
public sealed class ProductSeed
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Tagline { get; init; }
    public required string Description { get; init; }
    public decimal? PriceIls { get; init; }
    public required string CoverImage { get; init; }
    public List<GalleryImage> Gallery { get; init; } = new();
    public List<string> Features { get; init; } = new();
    public List<string> Included { get; init; } = new();
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public ProductStatus Status { get; init; }
    public int MinPlayers { get; init; } = 1;
    public int MaxPlayers { get; init; } = 4;
    public int? DurationMinutes { get; init; }
    public bool DurationIsMinimum { get; init; }
    public bool IsFree { get; init; }
    public string? ScenarioId { get; init; }
    public int SortOrder { get; init; }

    public static List<ProductSeed> LoadDefault() =>
        JsonSerializer.Deserialize<List<ProductSeed>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "products.he.json")), ScenarioCatalog.JsonOptions)!;

    /// <summary>
    /// Inserts products that do not exist yet. Existing rows are left alone, so prices and texts
    /// changed later by the admin are never overwritten on restart.
    /// </summary>
    public static async Task SeedAsync(PortalDbContext db, IEnumerable<ProductSeed> seeds)
    {
        var now = DateTime.UtcNow;
        foreach (var s in seeds)
        {
            if (await db.Products.AnyAsync(p => p.Id == s.Id)) continue;
            db.Products.Add(new Product
            {
                Id = s.Id, Name = s.Name, Tagline = s.Tagline, Description = s.Description,
                PriceIls = s.PriceIls, Currency = "ILS", CoverImage = s.CoverImage,
                GalleryJson = JsonSerializer.Serialize(s.Gallery, ScenarioCatalog.JsonOptions),
                FeaturesJson = JsonSerializer.Serialize(s.Features, ScenarioCatalog.JsonOptions),
                IncludedJson = JsonSerializer.Serialize(s.Included, ScenarioCatalog.JsonOptions),
                Status = s.Status, MinPlayers = s.MinPlayers, MaxPlayers = s.MaxPlayers, IsFree = s.IsFree,
                DurationMinutes = s.DurationMinutes, DurationIsMinimum = s.DurationIsMinimum,
                ScenarioId = s.ScenarioId, SortOrder = s.SortOrder, CreatedAt = now, UpdatedAt = now,
            });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Text corrections for rows that already exist: each one replaces one exact old line with the new one, only while the old
    /// line is still there, so it runs once and never touches anything the admin wrote. Nothing is deleted.
    /// </summary>
    public static readonly (string ProductId, string Old, string New)[] FeatureFixes =
    [
        // the last portal's card shows its scoring instead of its length
        ("last-portal", "25–35 דקות", "ניקוד אישי וקבוצתי"),
        // the Stone Maze's card speaks of the challenge, never of how many rooms it has
        ("stone-maze", "2 חדרים · 6 חידות", "חידות חשיבה ושיתוף פעולה"),
    ];

    /// <summary>
    /// Cover corrections for rows that already exist: the cover and its gallery picture change only while they still show
    /// the old picture, so a cover the admin chose later is never replaced.
    /// </summary>
    public static readonly (string ProductId, string Old, string New)[] CoverFixes =
    [
        // the couples game launched with the Stone Maze cover as a stand-in
        ("couples-cipher", "img/stone-maze/cover.jpg", "img/couples-cipher/cover.jpg"),
    ];

    public static async Task ApplyFeatureFixesAsync(PortalDbContext db)
    {
        foreach (var (id, oldText, newText) in FeatureFixes)
        {
            var p = await db.Products.FindAsync(id);
            if (p == null) continue;
            var features = JsonSerializer.Deserialize<List<string>>(p.FeaturesJson, ScenarioCatalog.JsonOptions) ?? [];
            var i = features.IndexOf(oldText);
            if (i < 0) continue;
            features[i] = newText;
            p.FeaturesJson = JsonSerializer.Serialize(features, ScenarioCatalog.JsonOptions);
            p.UpdatedAt = DateTime.UtcNow;
        }
        foreach (var (id, oldImg, newImg) in CoverFixes)
        {
            var p = await db.Products.FindAsync(id);
            if (p == null) continue;
            var changed = false;
            if (p.CoverImage == oldImg) { p.CoverImage = newImg; changed = true; }
            var gallery = JsonSerializer.Deserialize<List<GalleryImage>>(p.GalleryJson, ScenarioCatalog.JsonOptions) ?? [];
            if (gallery.Any(g => g.Src == oldImg))
            {
                gallery = gallery.Select(g => g.Src == oldImg ? g with { Src = newImg } : g).ToList();
                p.GalleryJson = JsonSerializer.Serialize(gallery, ScenarioCatalog.JsonOptions);
                changed = true;
            }
            if (changed) p.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }
}

/// <summary>The optional previous ("was") price. It is shown only; payments always use PriceIls.</summary>
public static class ProductPricing
{
    /// <summary>The previous price to show, or null: never for a free game, and only when it is above a set current price.</summary>
    public static decimal? ShownPreviousPrice(Product p) =>
        !p.IsFree && p.PriceIls is > 0 && p.PreviousPriceIls is { } was && was > p.PriceIls ? was : null;

    /// <summary>Checks a previous price against the current one; returns a Hebrew error for the admin, or null when valid.</summary>
    public static string? Validate(decimal? previous, decimal? current, bool isFree)
    {
        if (previous is not { } was) return null;
        if (isFree) return "למשחק חינמי אין מחיר קודם. השאירו את השדה ריק.";
        if (was <= 0 || was > 10000 || decimal.Round(was, 2) != was) return "המחיר הקודם צריך להיות סכום חיובי בשקלים, עד שתי ספרות אחרי הנקודה.";
        if (current is not > 0) return "אי אפשר לשמור מחיר קודם בלי מחיר נוכחי. קבעו מחיר נוכחי או מחקו את המחיר הקודם.";
        if (was <= current) return $"המחיר הקודם ({Money(was)} ₪) חייב להיות גבוה מהמחיר הנוכחי ({Money(current.Value)} ₪). תקנו אחד מהם, או מחקו את המחיר הקודם.";
        return null;
    }

    private static string Money(decimal v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Public view of a product for the catalog pages.</summary>
public static class ProductView
{
    public static object Build(Product p, ScenarioCatalog scenarios, Payments.PaymentGateway gateway, bool contactPayment)
    {
        var playable = Payments.PurchaseService.IsPlayable(p, scenarios);
        return new
        {
            p.Id, p.Name, p.Tagline, p.Description,
            Price = p.PriceIls, p.Currency, p.CoverImage,
            // display only: the struck-through "was" price; the charge is always Price
            PreviousPrice = ProductPricing.ShownPreviousPrice(p),
            Gallery = JsonNode.Parse(p.GalleryJson),
            Features = JsonNode.Parse(p.FeaturesJson),
            Included = JsonNode.Parse(p.IncludedJson),
            p.MinPlayers, p.MaxPlayers, p.ScenarioId, p.IsFree,
            // approximate play time; null = not set, the site shows nothing
            Duration = p.DurationMinutes is > 0 and var m ? new { Minutes = m, AtLeast = p.DurationIsMinimum } : null,
            // the game content exists on the server and can be played
            Playable = playable,
            PriceSet = p.PriceIls is > 0,
            Purchasable = Payments.PurchaseService.IsPurchasable(p, scenarios, contactPayment || gateway.Available),
            PaymentsAvailable = contactPayment || gateway.Available,
            // the payment is arranged with the site by contact, not on a payment page
            ContactPayment = contactPayment,
            TestPayments = !contactPayment && (gateway.Provider?.IsTest ?? false),
            // "open", "scheduled" or "paused"; a scheduled game shows its opening time (Israel time)
            SaleState = Payments.SaleWindow.State(p, DateTime.UtcNow),
            SaleOpensAt = p.SaleOpensAt,
            SaleOpensLabel = p.SaleOpensAt is { } at ? Payments.SaleWindow.Label(at) : null,
        };
    }
}
