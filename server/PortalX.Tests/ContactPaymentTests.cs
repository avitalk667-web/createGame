using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PortalX.Server.Admin;
using PortalX.Server.Data;
using PortalX.Server.Domain;
using PortalX.Server.Mail;
using PortalX.Server.Payments;
using static PortalX.Tests.TestPurchase;

namespace PortalX.Tests;

/// <summary>The admin's switch between the payment provider and a payment request by email, and orders paid outside the site.</summary>
[Collection(DatabaseCollection.Name)]
public class ContactPaymentTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _f;
    private readonly HubIntegrationTests.Factory _factory;
    private readonly FakeEmailSender _mail = new();

    public ContactPaymentTests(HubIntegrationTests.Factory factory)
    {
        _factory = factory;
        _f = With("sandbox");
    }

    private WebApplicationFactory<Program> With(string provider) => _factory.WithWebHostBuilder(b =>
    {
        b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Payments:Provider"] = provider,
            ["PORTALX_CONTACT_EMAIL"] = "info.portalx@gmail.com",
            ["RateLimits:PaymentRequestPer10Minutes"] = "100000",
        }));
        b.ConfigureTestServices(s => s.AddSingleton<IEmailSender>(_mail));
    });

    public Task InitializeAsync() => ClearModeAsync();
    /// <summary>The database is shared: every other test expects the provider mode.</summary>
    public Task DisposeAsync() => ClearModeAsync();

    private async Task ClearModeAsync()
    {
        using var scope = _f.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<PortalDbContext>().SiteSettings.Where(s => s.Key == PaymentModeService.Key).ExecuteDeleteAsync();
    }

    private static async Task<HttpClient> AdminAsync(WebApplicationFactory<Program> f)
    {
        var http = f.CreateClient();
        http.DefaultRequestHeaders.Add(AdminAuth.CsrfHeader, "1");
        (await http.PostAsJsonAsync("/api/admin/login", new { username = AdminTests.Username, password = AdminTests.Password })).EnsureSuccessStatusCode();
        return http;
    }

    private static Task<HttpResponseMessage> SwitchAsync(HttpClient admin, string mode) => admin.PutAsJsonAsync("/api/admin/payment-mode", new { mode });

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static Task<HttpResponseMessage> AskAsync(HttpClient http, Purchase p, object body)
    {
        var req = WithKey(HttpMethod.Post, $"/api/orders/{p.OrderId}/payment-request", p.Key);
        req.Content = JsonContent.Create(body);
        return http.SendAsync(req);
    }

    private static readonly object Buyer = new { name = "דוד", email = "Buyer@Example.org", phone = "050-0000000", method = "bit", message = "אשמח לביט <b>" };

    [Fact]
    public async Task Without_a_choice_the_site_pays_through_the_provider()
    {
        var http = _f.CreateClient();
        await EnsureProductAsync(_f.Services);
        var res = await http.PostAsJsonAsync("/api/orders", new { productId = ProductId });
        var o = await JsonAsync(res);
        Assert.False(o.GetProperty("contactPayment").GetBoolean());
        Assert.StartsWith("/sandbox-pay/", o.GetProperty("checkoutUrl").GetString());
        Assert.False((await http.GetFromJsonAsync<JsonElement>($"/api/products/{ProductId}")).GetProperty("contactPayment").GetBoolean());
    }

    [Fact]
    public async Task In_contact_mode_the_request_is_emailed_and_the_admin_marks_it_paid()
    {
        var http = _f.CreateClient();
        var admin = await AdminAsync(_f);
        (await SwitchAsync(admin, "contact")).EnsureSuccessStatusCode();
        await EnsureProductAsync(_f.Services);
        Assert.True((await http.GetFromJsonAsync<JsonElement>($"/api/products/{ProductId}")).GetProperty("contactPayment").GetBoolean());
        Assert.True((await http.GetFromJsonAsync<JsonElement>("/api/site")).GetProperty("contactPayment").GetBoolean());

        var p = await CreateOrderAsync(http, _f.Services);
        Assert.Equal("manual", (await OrderAsync(http, p)).GetProperty("provider").GetString());
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(http, p, Buyer)).StatusCode);
        var m = Assert.Single(_mail.Sent);
        Assert.Equal("info.portalx@gmail.com", m.To);
        Assert.Equal("buyer@example.org", m.ReplyTo);
        Assert.Contains(p.Number.ToString(), m.Subject);
        Assert.Contains("050-0000000", m.Text);
        Assert.Contains("אופן תשלום מועדף: ביט", m.Text);
        Assert.Contains("50 ₪", m.Text);
        Assert.DoesNotContain("<b>", m.Html);

        // nothing but the admin can make it paid
        Assert.Equal(HttpStatusCode.Conflict, (await OpenGameAsync(http, p)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsync($"/api/admin/orders/{p.OrderId}/mark-paid", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync("/api/payments/webhook/manual", new { })).StatusCode);

        var paid = await admin.PostAsync($"/api/admin/orders/{p.OrderId}/mark-paid", null);
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        var code = (await JsonAsync(paid)).GetProperty("gameCode").GetString();
        var after = await OrderAsync(http, p);
        Assert.Equal("paid", after.GetProperty("status").GetString());
        Assert.Equal(code, after.GetProperty("game").GetProperty("code").GetString());
        // a second click changes nothing, and a paid order cannot be asked about or cancelled
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/admin/orders/{p.OrderId}/mark-paid", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/admin/orders/{p.OrderId}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AskAsync(http, p, Buyer)).StatusCode);

        using var scope = _f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var order = await db.Orders.AsNoTracking().FirstAsync(o => o.Id == p.OrderId);
        Assert.Equal("buyer@example.org", order.Email);
        Assert.Null(order.PaymentVerifiedAt);
        Assert.Equal(1, await db.Entitlements.CountAsync(e => e.OrderId == p.OrderId));
    }

    [Fact]
    public async Task A_provider_order_cannot_be_marked_paid_by_hand_and_survives_the_switch()
    {
        var http = _f.CreateClient();
        var admin = await AdminAsync(_f);
        var p = await CreateOrderAsync(http, _f.Services);
        (await SwitchAsync(admin, "contact")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/admin/orders/{p.OrderId}/mark-paid", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AskAsync(http, p, Buyer)).StatusCode);
        // a payment page that was already open is still confirmed by its provider
        (await PayAsync(http, p)).EnsureSuccessStatusCode();
        Assert.Equal("paid", (await OrderAsync(http, p)).GetProperty("status").GetString());

        (await SwitchAsync(admin, "provider")).EnsureSuccessStatusCode();
        var back = await JsonAsync(await http.PostAsJsonAsync("/api/orders", new { productId = ProductId }));
        Assert.StartsWith("/sandbox-pay/", back.GetProperty("checkoutUrl").GetString());
    }

    [Fact]
    public async Task Cancelling_frees_a_single_use_coupon()
    {
        var http = _f.CreateClient();
        var admin = await AdminAsync(_f);
        await EnsureProductAsync(_f.Services);
        (await SwitchAsync(admin, "contact")).EnsureSuccessStatusCode();
        var code = "MAN" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        (await admin.PostAsJsonAsync("/api/admin/coupons", new { code, name = "בדיקה", kind = "fixed", value = 10, productIds = new[] { ProductId }, maxRedemptions = 1, active = true })).EnsureSuccessStatusCode();
        var first = await http.PostAsJsonAsync("/api/orders", new { productId = ProductId, couponCode = code });
        first.EnsureSuccessStatusCode();
        var o = await JsonAsync(first);
        Assert.Equal(40m, o.GetProperty("price").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/orders", new { productId = ProductId, couponCode = code })).StatusCode);
        (await admin.PostAsync($"/api/admin/orders/{o.GetProperty("orderId").GetGuid()}/cancel", null)).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("/api/orders", new { productId = ProductId, couponCode = code })).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Bad_requests_send_nothing_and_a_failed_email_is_reported()
    {
        var http = _f.CreateClient();
        (await SwitchAsync(await AdminAsync(_f), "contact")).EnsureSuccessStatusCode();
        var p = await CreateOrderAsync(http, _f.Services);
        Assert.Equal(HttpStatusCode.BadRequest, (await AskAsync(http, p, new { name = "", email = "a@example.org", method = "bit" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AskAsync(http, p, new { name = "דוד", email = "a@example.org\r\nBcc: x@evil.test", method = "bit" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AskAsync(http, p, new { name = "דוד", email = "", method = "bit" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AskAsync(http, p, new { name = "דוד", email = "a@example.org" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AskAsync(http, p, new { name = "דוד", email = "a@example.org", method = "cash" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AskAsync(http, p with { Key = "wrong" }, Buyer)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(http, p, new { name = "bot", email = "a@example.org", method = "bit", website = "http://spam.test" })).StatusCode);
        Assert.Empty(_mail.Sent);
        _mail.FailNext = 1;
        var failed = await AskAsync(http, p, Buyer);
        Assert.Equal(HttpStatusCode.BadGateway, failed.StatusCode);
        Assert.Contains(p.Number.ToString(), await failed.Content.ReadAsStringAsync());
        // trying again uses the same order
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(http, p, Buyer)).StatusCode);
    }

    [Fact]
    public async Task Contact_mode_sells_without_any_provider_but_never_switches_to_a_missing_one()
    {
        var f = With("none");
        var http = f.CreateClient();
        var admin = await AdminAsync(f);
        await EnsureProductAsync(f.Services);
        Assert.False((await http.GetFromJsonAsync<JsonElement>($"/api/products/{ProductId}")).GetProperty("purchasable").GetBoolean());
        (await SwitchAsync(admin, "contact")).EnsureSuccessStatusCode();
        Assert.True((await http.GetFromJsonAsync<JsonElement>($"/api/products/{ProductId}")).GetProperty("purchasable").GetBoolean());
        await CreateOrderAsync(http, f.Services);
        Assert.Equal(HttpStatusCode.Conflict, (await SwitchAsync(admin, "provider")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SwitchAsync(admin, "x")).StatusCode);
        Assert.Equal("contact", (await admin.GetFromJsonAsync<JsonElement>("/api/admin/payment-mode")).GetProperty("mode").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await SwitchAsync(http, "contact")).StatusCode);
    }
}
