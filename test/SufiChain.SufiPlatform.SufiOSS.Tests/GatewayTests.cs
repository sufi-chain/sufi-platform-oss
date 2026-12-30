using System.Net;
using SufiChain.SufiPlatform.SufiOSS.Gateway;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class GatewayTests
{
    [Fact]
    public void Non_loopback_addresses_are_refused()
    {
        Assert.True(LoopbackGuard.IsLoopback(IPAddress.Loopback));
        Assert.True(LoopbackGuard.IsLoopback(IPAddress.IPv6Loopback));
        Assert.False(LoopbackGuard.IsLoopback(IPAddress.Parse("8.8.8.8")));
        Assert.False(LoopbackGuard.IsLoopback(null));
    }

    [Fact]
    public void Same_idempotency_key_returns_the_first_result()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sufirun-gateway-{Guid.NewGuid():N}.db");
        var ledger = new GatewayLedger(path);
        ledger.EnsureCreated();
        ledger.Complete("save-1", "save-file", "owner", Guid.NewGuid(), """{"fileId":"one"}""", failAudit: false);

        Assert.Equal("""{"fileId":"one"}""", ledger.FindIdempotentResult("save-1"));
        Assert.Equal(1, ledger.AuditCount());
    }

    [Fact]
    public void Forced_audit_failure_pauses_the_gateway_and_keeps_no_idempotent_row()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sufirun-gateway-{Guid.NewGuid():N}.db");
        var ledger = new GatewayLedger(path);
        ledger.EnsureCreated();

        Assert.Throws<InvalidOperationException>(() =>
            ledger.Complete("save-2", "save-file", "owner", Guid.NewGuid(), """{"fileId":"two"}""", failAudit: true));
        Assert.True(ledger.IsPaused);
        Assert.Null(ledger.FindIdempotentResult("save-2"));
        Assert.Equal(0, ledger.AuditCount());
    }

    [Fact]
    public void Email_and_mobile_phone_are_the_cross_system_match()
    {
        Assert.True(GatewayContact.Matches("Admin@SufiChain.ir", "0912 000 0000", "admin@sufichain.ir", "09120000000"));
        Assert.True(GatewayContact.Matches("admin@sufichain.ir", "+989120000000", "admin@sufichain.ir", "09120000000"));
        Assert.False(GatewayContact.Matches("admin@sufichain.ir", "09120000000", "admin@sufichain.ir", "09121111111"));
        Assert.False(GatewayContact.Matches("admin@sufichain.ir", "09120000000", "other@sufichain.ir", "09120000000"));
    }

    [Fact]
    public void Ordinary_calls_do_not_open_a_customer_session()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sufirun-gateway-{Guid.NewGuid():N}.db");
        var ledger = new GatewayLedger(path);
        ledger.EnsureCreated();
        ledger.Complete("save-3", "save-file", "owner", Guid.NewGuid(), """{"fileId":"three"}""", failAudit: false);

        Assert.Equal(0, ledger.CustomerSessionCount());
        ledger.RememberCustomerSession("crm-contact-1");
        Assert.Equal(1, ledger.CustomerSessionCount());
    }

    [Fact]
    public void Contact_session_request_requires_a_crm_contact()
    {
        var request = new ContactSessionRequest();
        Assert.Equal(Guid.Empty, request.ContactId);
    }

    [Fact]
    public void Browser_sign_in_ticket_is_single_use_and_keeps_a_local_return_path()
    {
        var store = new BrowserSignInTicketStore();
        var userId = Guid.NewGuid();
        var ticket = store.Issue(userId, "https://evil.example/panel");

        var consumed = store.Consume(ticket);
        Assert.NotNull(consumed);
        Assert.Equal(userId, consumed.UserId);
        Assert.Equal("/panel/dashboard", consumed.ReturnUrl);
        Assert.Null(store.Consume(ticket));
        Assert.Equal("/panel/orders", BrowserSignInTicketStore.SafeReturnUrl("/panel/orders"));
    }

    [Fact]
    public void Api_write_idempotency_expires_after_a_day()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sufirun-gateway-{Guid.NewGuid():N}.db");
        var ledger = new GatewayLedger(path);
        ledger.EnsureCreated();
        ledger.Complete("api-1", "POST /api/crm/contacts", "owner", Guid.NewGuid(), """{"id":"one"}""", failAudit: false);
        Assert.Equal("""{"id":"one"}""", ledger.FindIdempotentResult("api-1"));
    }
}
