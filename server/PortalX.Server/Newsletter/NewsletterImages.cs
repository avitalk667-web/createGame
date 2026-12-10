using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using PortalX.Server.Data;
using PortalX.Server.Domain;

namespace PortalX.Server.Newsletter;

public sealed record NewsletterImageUpload(string? Name, string? Data, int Width, int Height);

/// <summary>
/// Pictures for the mailings, uploaded in the admin area. The browser already shrinks a picture (JPEG, at most 1200px
/// wide) before sending it; the server checks the bytes really are a JPEG or PNG of a sensible size and keeps them in
/// the database. A picture is never changed after upload, so its address can be cached for good.
/// </summary>
public sealed class NewsletterImages(PortalDbContext db)
{
    public const string Path = "/media/mail/";
    public const int MaxBytes = 1_500_000;
    public const int MaxSide = 2400;

    /// <summary>The address a mailing stores: a page of the site, made absolute when the email is written.</summary>
    public static string UrlOf(Guid id, string contentType) => $"{Path}{id:N}.{(contentType == "image/png" ? "png" : "jpg")}";

    /// <summary>"/media/mail/{32 hex}.jpg|png" — the only site path a mailing picture may have.</summary>
    public static bool IsOwnPath(string? url) =>
        url != null && url.StartsWith(Path) && TryParseFile(url[Path.Length..], out _);

    public static bool TryParseFile(string file, out Guid id)
    {
        id = Guid.Empty;
        var dot = file.LastIndexOf('.');
        if (dot != 32 || file[(dot + 1)..] is not ("jpg" or "png")) return false;
        return Guid.TryParseExact(file[..dot], "N", out id);
    }

    public static string? Sniff(byte[] b) =>
        b.Length > 8 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF ? "image/jpeg"
        : b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 && b[4] == 0x0D && b[5] == 0x0A ? "image/png"
        : null;

    public async Task<object> ListAsync()
    {
        var rows = await db.NewsletterImages.AsNoTracking().OrderByDescending(i => i.CreatedAt)
            .Select(i => new { i.Id, i.Name, i.ContentType, i.Bytes, i.Width, i.Height, i.CreatedAt })
            .Take(200).ToListAsync();
        return new { images = rows.Select(i => new { id = i.Id, i.Name, i.Bytes, i.Width, i.Height, i.CreatedAt, url = UrlOf(i.Id, i.ContentType) }) };
    }

    /// <summary>Stores the picture, or returns the problem in Hebrew for the admin.</summary>
    public async Task<(NewsletterImage? Image, string? Problem)> UploadAsync(NewsletterImageUpload req, string? by)
    {
        var raw = (req.Data ?? "").Trim();
        var comma = raw.IndexOf(',');
        if (raw.StartsWith("data:") && comma > 0) raw = raw[(comma + 1)..];
        if (raw.Length == 0) return (null, "לא נבחרה תמונה.");
        if (raw.Length > MaxBytes / 3 * 4 + 8) return (null, "התמונה גדולה מדי (עד 1.5MB אחרי הכיווץ).");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(raw); } catch (FormatException) { return (null, "קובץ התמונה פגום."); }
        if (bytes.Length > MaxBytes) return (null, "התמונה גדולה מדי (עד 1.5MB אחרי הכיווץ).");
        var type = Sniff(bytes);
        if (type == null) return (null, "אפשר להעלות רק תמונת JPG או PNG.");
        if (req.Width is < 1 or > MaxSide || req.Height is < 1 or > MaxSide) return (null, "מידות התמונה לא תקינות.");
        var name = (req.Name ?? "").Trim();
        if (name.Length == 0) name = "תמונה";
        if (name.Length > 120) name = name[..120];
        var image = new NewsletterImage
        {
            Id = Guid.NewGuid(), Name = name, ContentType = type, Data = bytes, Bytes = bytes.Length,
            Width = req.Width, Height = req.Height, CreatedAt = DateTime.UtcNow, CreatedBy = by is { Length: > 64 } ? by[..64] : by,
        };
        db.NewsletterImages.Add(image);
        await db.SaveChangesAsync();
        return (image, null);
    }

    // pictures never change, so a few recent ones are kept in memory (the database may be asleep when Gmail asks)
    private static readonly ConcurrentDictionary<Guid, (byte[] Data, string Type)> Cache = new();
    private const int CacheItems = 40;

    public async Task<(byte[] Data, string Type)?> GetAsync(Guid id)
    {
        if (Cache.TryGetValue(id, out var hit)) return hit;
        var row = await db.NewsletterImages.AsNoTracking().Where(i => i.Id == id)
            .Select(i => new { i.Data, i.ContentType }).FirstOrDefaultAsync();
        if (row == null) return null;
        if (Cache.Count >= CacheItems) Cache.Clear();
        return Cache[id] = (row.Data, row.ContentType);
    }
}
