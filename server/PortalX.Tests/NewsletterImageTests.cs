using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using PortalX.Server.Admin;
using PortalX.Server.Newsletter;

namespace PortalX.Tests;

[Collection(DatabaseCollection.Name)]
public class NewsletterImageTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string Site = "https://portalx.test";
    // a real 1×1 PNG
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";
    private readonly HubIntegrationTests.Factory _factory;

    public NewsletterImageTests(HubIntegrationTests.Factory factory) => _factory = factory;

    private WebApplicationFactory<Program> Site_() => _factory.WithWebHostBuilder(b =>
        b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["PORTALX_SITE_URL"] = Site })));

    private static async Task<HttpClient> AdminAsync(WebApplicationFactory<Program> f)
    {
        var admin = f.CreateClient();
        (await admin.PostAsJsonAsync("/api/admin/login", new { username = AdminTests.Username, password = AdminTests.Password })).EnsureSuccessStatusCode();
        admin.DefaultRequestHeaders.Add(AdminAuth.CsrfHeader, "1");
        return admin;
    }

    [Fact]
    public async Task Only_the_admin_uploads_only_real_pictures_and_everyone_gets_them_cached_for_good()
    {
        var f = Site_();
        var anon = f.CreateClient();
        anon.DefaultRequestHeaders.Add(AdminAuth.CsrfHeader, "1");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/admin/newsletters/images", new { name = "x", data = Png, width = 1, height = 1 })).StatusCode);

        var admin = await AdminAsync(f);
        // not a picture (an SVG/HTML text), broken base64, nonsense sizes: all refused
        var svg = Convert.ToBase64String("<svg xmlns='http://www.w3.org/2000/svg' onload='alert(1)'/>"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/newsletters/images", new { name = "x", data = svg, width = 1, height = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/newsletters/images", new { name = "x", data = "@@not base64@@", width = 1, height = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/newsletters/images", new { name = "x", data = Png, width = 0, height = 1 })).StatusCode);
        var huge = Convert.ToBase64String([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. new byte[NewsletterImages.MaxBytes]]);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/newsletters/images", new { name = "x", data = huge, width = 1, height = 1 })).StatusCode);

        var up = await admin.PostAsJsonAsync("/api/admin/newsletters/images", new { name = "חידת חנוכה", data = "data:image/png;base64," + Png, width = 1, height = 1 });
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        var body = await up.Content.ReadFromJsonAsync<JsonElement>(Json);
        var url = body.GetProperty("url").GetString()!;
        Assert.Matches("^/media/mail/[0-9a-f]{32}\\.png$", url);
        Assert.True(NewsletterImages.IsOwnPath(url));

        var list = await admin.GetFromJsonAsync<JsonElement>("/api/admin/newsletters/images", Json);
        Assert.Contains(list.GetProperty("images").EnumerateArray(), i => i.GetProperty("url").GetString() == url && i.GetProperty("name").GetString() == "חידת חנוכה");

        // public, no login: the same bytes, the right type, cached for a year
        var got = await f.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, got.StatusCode);
        Assert.Equal("image/png", got.Content.Headers.ContentType!.MediaType);
        Assert.Contains("immutable", got.Headers.CacheControl!.ToString());
        Assert.Equal(Convert.FromBase64String(Png), await got.Content.ReadAsByteArrayAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await f.CreateClient().GetAsync($"/media/mail/{Guid.NewGuid():N}.jpg")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.CreateClient().GetAsync("/media/mail/..%2F..%2Fappsettings.json")).StatusCode);
    }

    private static NewsletterContent WithPictures()
    {
        var c = NewsletterContent.Hanukkah();
        c.Sections[0].ImageUrl = $"/media/mail/{Guid.NewGuid():N}.jpg";
        c.Sections[1].ImageUrl = $"/media/mail/{Guid.NewGuid():N}.jpg";
        return c;
    }

    [Fact]
    public void A_picture_needs_an_uploaded_or_https_address_and_a_description()
    {
        Assert.Equal("באזור מסוג תמונה צריך לבחור תמונה.", NewsletterContent.Hanukkah().Validate());
        Assert.Null(WithPictures().Validate());

        var c = WithPictures(); c.Sections[0].ImageUrl = "http://evil.example/x.jpg";
        Assert.NotNull(c.Validate());
        c = WithPictures(); c.Sections[0].ImageUrl = "/anything/else.jpg";
        Assert.NotNull(c.Validate());
        c = WithPictures(); c.Sections[0].ImageUrl = "https://cdn.example.com/banner.jpg";
        Assert.Null(c.Validate());
        c = WithPictures(); c.Sections[1].ImageAlt = " ";
        Assert.NotNull(c.Validate());
        c = WithPictures(); c.Sections[0].ImageLink = "javascript:alert(1)";
        Assert.NotNull(c.Validate());
        // a riddle may be only a picture (no code rows)
        c = WithPictures(); Assert.Empty(c.Sections[1].Clues); Assert.Null(c.Validate());
    }

    [Fact]
    public void The_banner_is_a_tracked_full_width_link_and_the_riddle_picture_sits_in_its_card()
    {
        var c = WithPictures();
        var tracked = new Dictionary<string, string> { ["image1"] = Site + "/newsletter/click/AAAAAAAAAAAAAAAAAAAAAAAA.1", ["cta"] = Site + "/newsletter/click/AAAAAAAAAAAAAAAAAAAAAAAA.2" };
        var r = new NewsletterRecipient("a@example.org", "דנה", null, null, tracked);
        var html = NewsletterTemplate.Html(c, r, new NewsletterSite(Site, "info@portalx.test"));

        Assert.Contains($"src=\"{Site}{c.Sections[0].ImageUrl}\"", html);
        Assert.Contains($"src=\"{Site}{c.Sections[1].ImageUrl}\"", html);
        Assert.Contains($"<a href=\"{tracked["image1"]}\"", html);
        Assert.DoesNotContain("hanukkah-oil", html); // every link goes through tracking
        Assert.Contains(System.Net.WebUtility.HtmlEncode(c.Sections[1].ImageAlt), html);
        Assert.Contains("white-space:nowrap", html);
        Assert.Contains(">PORTAL-24</span>", html);
        // the plain-text twin names the pictures and keeps the banner's link
        var text = NewsletterTemplate.Text(c, r, new NewsletterSite(Site, "info@portalx.test"));
        Assert.Contains($"[{c.Sections[0].ImageAlt}]", text);
        Assert.Contains(tracked["image1"], text);

        var plan = NewsletterTracking.Plan(c);
        var banner = Assert.Single(plan, p => p.Kind == "image1");
        Assert.Equal("game", banner.Category);
        Assert.Equal("/games/hanukkah-oil?coupon=PORTAL-24", banner.Destination);
        Assert.DoesNotContain(plan, p => p.Kind == "image2"); // the riddle picture is not a link
    }
}
