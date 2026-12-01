using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PortalX.Server.Data;
using PortalX.Server.Demo;

namespace PortalX.Tests;

/// <summary>
/// The Hanukkah pre-order campaign on the taste's finish screen: the holiday's start from the Hebrew calendar (Israel
/// time), the one place it can be set by hand, and its funnel steps counted once per session (or per session and game).
/// </summary>
[Collection(DatabaseCollection.Name)]
public class HanukkahPromoTests(HubIntegrationTests.Factory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static HanukkahPromo Promo(Dictionary<string, string?>? settings = null) =>
        new(new ConfigurationBuilder().AddInMemoryCollection(settings ?? new()).Build());

    // ------------------------------------------------------------------ the date

    [Theory]
    // the first candle, 24 Kislev in the evening (Israel winter time is UTC+2): 2026 → 4 December, 2027 → 24 December, 2028 → 12 December
    [InlineData(5787, "2026-12-04T14:30:00Z")]
    [InlineData(5788, "2027-12-24T14:30:00Z")]
    [InlineData(5789, "2028-12-12T14:30:00Z")]
    public void The_start_comes_from_the_Hebrew_calendar(int year, string expected)
    {
        Assert.Equal(DateTime.Parse(expected).ToUniversalTime(), Promo().StartOf(year));
    }

    [Fact]
    public void Before_during_and_after_the_holiday()
    {
        var promo = Promo();
        var before = promo.Get(new DateTime(2026, 12, 1, 7, 0, 0, DateTimeKind.Utc));
        Assert.Equal("before", before.Phase);
        Assert.Equal(new DateTime(2026, 12, 4, 14, 30, 0, DateTimeKind.Utc), before.StartsAt);
        Assert.Equal("04.12.2026 בשעה 16:30", before.StartsAtText);
        Assert.Equal("hebrew-calendar", before.Source);

        // during the eight days the countdown is over (never negative): the same start, phase "during"
        var during = promo.Get(new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal("during", during.Phase);
        Assert.Equal(before.StartsAt, during.StartsAt);

        // once it ended, the next year's Hanukkah
        var later = promo.Get(new DateTime(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal("before", later.Phase);
        Assert.Equal(new DateTime(2027, 12, 24, 14, 30, 0, DateTimeKind.Utc), later.StartsAt);
    }

    [Fact]
    public void The_start_can_be_set_in_one_place()
    {
        var exact = Promo(new() { ["Hanukkah:StartsAt"] = "2026-12-04T16:45" }).Get(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.Equal(new DateTime(2026, 12, 4, 14, 45, 0, DateTimeKind.Utc), exact.StartsAt);
        Assert.Equal("config", exact.Source);

        var time = Promo(new() { ["Hanukkah:CandleLightingTime"] = "17:05" }).StartOf(5787);
        Assert.Equal(new DateTime(2026, 12, 4, 15, 5, 0, DateTimeKind.Utc), time);

        Assert.False(Promo(new() { ["Hanukkah:Enabled"] = "false" }).Get(DateTime.UtcNow).Enabled);
        // a broken value falls back to the calendar and the default time
        Assert.Equal("hebrew-calendar", Promo(new() { ["Hanukkah:StartsAt"] = "not a date", ["Hanukkah:CandleLightingTime"] = "25:99" })
            .Get(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)).Source);
    }

    [Fact]
    public async Task The_endpoint_gives_the_start_and_the_server_clock()
    {
        var c = factory.CreateClient();
        var r = await c.GetAsync("/api/taste/hanukkah");
        r.EnsureSuccessStatusCode();
        Assert.Equal("no-store", r.Headers.CacheControl?.ToString());
        var info = (await r.Content.ReadFromJsonAsync<HanukkahInfo>(Json))!;
        Assert.True(info.EndsAt > info.StartsAt);
        Assert.True(Math.Abs((info.ServerNow - DateTime.UtcNow).TotalMinutes) < 5);
        Assert.Contains(info.Phase, new[] { "before", "during" });
    }

    // ------------------------------------------------------------------ the funnel

    private HttpClient Browser() => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static Task<HttpResponseMessage> Report(HttpClient c, string type, string? productId = null) =>
        c.PostAsJsonAsync("/api/taste/event", new { type, productId, device = "mobile" });

    private async Task<T> Db<T>(Func<PortalDbContext, Task<T>> q)
    {
        using var scope = factory.Services.CreateScope();
        return await q(scope.ServiceProvider.GetRequiredService<PortalDbContext>());
    }

    [Fact]
    public async Task Campaign_steps_count_only_after_the_door_opened_and_never_twice()
    {
        await TestPurchase.EnsureProductAsync(factory.Services);
        var c = Browser();
        var since = DateTime.UtcNow.AddSeconds(-1);
        (await c.PostAsJsonAsync("/api/taste/start", new { })).EnsureSuccessStatusCode();
        var id = await Db(db => db.DemoSessions.Where(s => s.CreatedAt >= since).OrderByDescending(s => s.CreatedAt).Select(s => s.Id).FirstAsync());
        Task<List<(string Type, string? ProductId)>> Events() => Db(async db =>
            (await db.DemoEvents.Where(e => e.SessionId == id).Select(e => new { e.Type, e.ProductId }).ToListAsync())
                .Select(e => (e.Type, e.ProductId)).ToList());

        // before the right code: accepted (the page never fails) but not counted
        Assert.Equal(HttpStatusCode.NoContent, (await Report(c, "hanukkah_promo_view")).StatusCode);
        await Report(c, "game_card_view", TestPurchase.ProductId);
        Assert.DoesNotContain(await Events(), e => e.Type is "hanukkah_promo_view" or "game_card_view");

        (await c.PostAsJsonAsync("/api/taste/code", new { code = "2741" })).EnsureSuccessStatusCode();
        foreach (var step in new[] { "hanukkah_promo_view", "countdown_view", "coupon_displayed" })
        {
            Assert.Equal(HttpStatusCode.NoContent, (await Report(c, step)).StatusCode);
            await Report(c, step); // a refresh, a second tab
        }
        foreach (var step in new[] { "game_card_view", "game_card_click", "purchase_cta_click" })
        {
            await Report(c, step, TestPurchase.ProductId);
            await Report(c, step, TestPurchase.ProductId);
            await Report(c, step, "no-such-game");
            await Report(c, step); // no game
        }

        var events = await Events();
        foreach (var step in new[] { "hanukkah_promo_view", "countdown_view", "coupon_displayed" })
            Assert.Single(events, e => e.Type == step);
        foreach (var step in new[] { "game_card_view", "game_card_click", "purchase_cta_click" })
            Assert.Equal(TestPurchase.ProductId, Assert.Single(events, e => e.Type == step).ProductId);
    }

    [Fact]
    public async Task The_admin_funnel_shows_the_campaign()
    {
        await TestPurchase.EnsureProductAsync(factory.Services);
        var c = Browser();
        (await c.PostAsJsonAsync("/api/taste/start", new { })).EnsureSuccessStatusCode();
        (await c.PostAsJsonAsync("/api/taste/code", new { code = "2741" })).EnsureSuccessStatusCode();
        await Report(c, "hanukkah_promo_view");
        await Report(c, "game_card_view", TestPurchase.ProductId);
        await Report(c, "purchase_cta_click", TestPurchase.ProductId);

        using var scope = factory.Services.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<DemoAdmin>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = JsonSerializer.SerializeToElement(await admin.GetAsync(new PortalX.Server.Admin.StatisticsFilter(today.AddDays(-1), today.AddDays(1), "day")), Json);
        var h = result.GetProperty("hanukkah");
        Assert.True(h.GetProperty("promoViewed").GetInt32() >= 1);
        Assert.True(h.GetProperty("cardClicked").GetInt32() >= 1);
        Assert.True(h.GetProperty("ctaClicked").GetInt32() >= 1);
        Assert.True(h.GetProperty("rates").GetProperty("gamesShown").GetDouble() > 0);
        Assert.Contains(h.GetProperty("games").EnumerateArray(), g => g.GetProperty("productId").GetString() == TestPurchase.ProductId);
    }
}
