using System.Net;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.Client.Tests;

public class WhatsAppAdminApiClientTests
{
    [Fact]
    public async Task GetWaAccountsAsync_ParsesAccountsAndStores()
    {
        var body = """
        {"success":true,"data":{
          "accounts":[{"id":1,"store_id":null,"store_name":null,"account_name":"Main","waba_id":"w1",
            "phone_number_id":"p1","sender_display_number":null,"app_id":null,"webhook_verify_token":null,
            "api_version":"v21.0","is_active":true}],
          "stores":[{"id":1,"store_name":"Main"}],"table_missing":false}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetWaAccountsAsync();

        Assert.Single(result.Accounts);
        Assert.Equal("Main", result.Accounts[0].AccountName);
        Assert.False(result.TableMissing);
    }

    [Fact]
    public async Task SaveWaAccountAsync_SendsCredentials_OnlyWhenProvided()
    {
        var body = """{"success":true,"data":{"id":5}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.SaveWaAccountAsync(new SaveWaAccountRequest
        {
            AccountName = "Main", WabaId = "w1", PhoneNumberId = "p1", ApiVersion = "v21.0", AccessToken = "TOK", IsActive = true,
        });

        Assert.Equal(5, result.Id);
        Assert.Contains("\"access_token\":\"TOK\"", handler.LastRequestBody);
        Assert.Equal("/api/mobile/wa_account_save", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task DeleteWaAccountAsync_ThrowsWithServerMessage_WhenAccountHasHistory()
    {
        var body = """{"success":false,"error":{"code":"validation_failed","message":"This account cannot be deleted because messages were already sent with it (their history refers to it). Edit it and untick \"Active\" instead."}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.UnprocessableEntity, body));

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.DeleteWaAccountAsync(1));

        Assert.Contains("cannot be deleted", ex.Message);
    }

    [Fact]
    public async Task GetWaTemplatesAsync_ParsesTemplatesAndKnownVariables()
    {
        var body = """
        {"success":true,"data":{
          "templates":[{"id":1,"template_key":"order_ready","channel":"WhatsApp","subject":null,"body":"Hi {customer_name}","is_active":true,"provider_template_name":null,"language":null}],
          "known_variables":["{customer_name}","{order_number}"]}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetWaTemplatesAsync();

        Assert.Single(result.Templates);
        Assert.Equal("order_ready", result.Templates[0].TemplateKey);
        Assert.Contains("{customer_name}", result.KnownVariables);
    }

    [Fact]
    public async Task SaveWaTemplateAsync_DuplicateKey_ThrowsWithServerMessage()
    {
        var body = """{"success":false,"error":{"code":"validation_failed","message":"That template key + channel combination already exists."}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.UnprocessableEntity, body));

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.SaveWaTemplateAsync(new SaveWaTemplateRequest { TemplateKey = "order_ready", Channel = "WhatsApp", Body = "dup" }));

        Assert.Contains("already exists", ex.Message);
    }

    [Fact]
    public async Task DeleteWaTemplateAsync_ParsesDeletedFlag()
    {
        var body = """{"success":true,"data":{"deleted":true}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.DeleteWaTemplateAsync(1);

        Assert.True(result.Deleted);
    }

    [Fact]
    public async Task GetWaAnalyticsAsync_BuildsDateRangeQuery_AndParsesRates()
    {
        var body = """
        {"success":true,"data":{"date_from":"2026-11-01","date_to":"2026-11-13","queue_missing":false,
          "counters":{"queued":1,"sent":1,"delivered":1,"read":1,"failed":1},
          "delivery_rate":66.7,"read_rate":33.3,"failure_rate":20.0,
          "campaign_stats":[{"id":1,"campaign_name":"Diwali Offer","recipients":2,"sent":1,"delivered":1,"read":0,"failed":0}]}}
        """;
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.GetWaAnalyticsAsync("2026-11-01", "2026-11-13");

        Assert.Equal(66.7m, result.DeliveryRate);
        Assert.Single(result.CampaignStats);
        Assert.Equal("Diwali Offer", result.CampaignStats[0].CampaignName);
        Assert.Equal("?date_from=2026-11-01&date_to=2026-11-13", handler.LastRequest!.RequestUri!.Query);
    }

    [Fact]
    public async Task GetWaMarketingRulesAsync_ParsesSegmentsRulesAndLookups()
    {
        var body = """
        {"success":true,"data":{
          "segments":[{"key":"new_customers","label":"New Customers (30 days)"}],
          "rules":[{"id":1,"rule_name":"Win back","segment_key":"new_customers","template_id":2,"template_key":"order_ready","store_id":null,"store_name":null,"is_active":false}],
          "templates":[{"id":2,"template_key":"order_ready"}],
          "stores":[{"id":1,"store_name":"Main"}],"table_missing":false}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetWaMarketingRulesAsync();

        Assert.Single(result.Rules);
        Assert.Equal("Win back", result.Rules[0].RuleName);
        Assert.Equal("new_customers", result.Segments[0].Key);
    }

    [Fact]
    public async Task SaveMarketingRuleAsync_ParsesNewId()
    {
        var body = """{"success":true,"data":{"id":7}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.SaveMarketingRuleAsync(new SaveMarketingRuleRequest { RuleName = "Win back", SegmentKey = "new_customers", TemplateId = 2 });

        Assert.Equal(7, result.Id);
    }

    [Fact]
    public async Task ToggleMarketingRuleAsync_PostsToToggleEndpoint()
    {
        var body = """{"success":true,"data":{"toggled":true}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        await client.ToggleMarketingRuleAsync(7);

        Assert.Equal("/api/mobile/wa_marketing_rule_toggle", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.Contains("\"id\":7", handler.LastRequestBody);
    }

    [Fact]
    public async Task GetRateListPriceListsAsync_ParsesList()
    {
        var body = """{"success":true,"data":{"price_lists":[{"id":1,"price_list_name":"Default"}]}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetRateListPriceListsAsync();

        Assert.Equal("Default", result.PriceLists[0].PriceListName);
    }

    [Fact]
    public async Task SendRateListAsync_ParsesSentFlag()
    {
        var body = """{"success":true,"data":{"sent":true}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.SendRateListAsync(new SendRateListRequest { CustomerId = 2, PriceListId = 1 });

        Assert.True(result.Sent);
        Assert.Equal("/api/mobile/wa_rate_list_send", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task GetWaInboxTemplatesAsync_ParsesTemplates()
    {
        var body = """{"success":true,"data":{"templates":[{"template_key":"order_ready","body":"Hi {customer_name}","provider_template_name":"order_ready_en"}]}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetWaInboxTemplatesAsync();

        Assert.Single(result.Templates);
        Assert.Equal("order_ready_en", result.Templates[0].ProviderTemplateName);
    }

    [Fact]
    public async Task GetWaCampaignsAsync_ParsesCampaignsAndLookups()
    {
        var body = """
        {"success":true,"data":{
          "segments":[{"key":"new_customers","label":"New Customers (30 days)"}],
          "templates":[{"id":2,"template_key":"order_ready"}],
          "store_options":[{"id":1,"store_name":"Main"}],
          "campaigns":[{"id":1,"campaign_name":"Diwali Offer","segment_key":"new_customers","template_key":"order_ready","store_id":null,"status":"Sending","recipient_count":1,"created_at":"2026-11-13 10:00:00"}],
          "table_missing":false}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetWaCampaignsAsync();

        Assert.Single(result.Campaigns);
        Assert.Equal("Diwali Offer", result.Campaigns[0].CampaignName);
    }

    [Fact]
    public async Task PreviewWaCampaignAsync_BuildsSegmentQuery_AndParsesRecipients()
    {
        var body = """{"success":true,"data":{"recipients":[{"id":2,"full_name":"Plain","mobile":"8888888888"}]}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.PreviewWaCampaignAsync("new_customers");

        Assert.Single(result.Recipients);
        Assert.Equal("?segment=new_customers", handler.LastRequest!.RequestUri!.Query);
    }

    [Fact]
    public async Task SendWaCampaignAsync_WithoutMedia_SendsPlainFields()
    {
        var body = """{"success":true,"data":{"campaign_id":9,"queued":1,"skipped":0,"message":"Campaign queued."}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.SendWaCampaignAsync("Diwali Offer", "new_customers", 2, null, null);

        Assert.Equal(9, result.CampaignId);
        Assert.Equal(1, result.Queued);
        Assert.DoesNotContain("name=media", handler.LastRequestBody);
        Assert.Contains("name=campaign_name", handler.LastRequestBody);
    }

    [Fact]
    public async Task SendWaCampaignAsync_WithMedia_IncludesMediaPart_AndStoreId()
    {
        var body = """{"success":true,"data":{"campaign_id":10,"queued":1,"skipped":0,"message":"Campaign queued."}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.SendWaCampaignAsync("Photo Blast", "new_customers", 2, 1, ("promo.jpg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));

        Assert.Equal(10, result.CampaignId);
        Assert.Contains("name=media", handler.LastRequestBody);
        Assert.Contains("promo.jpg", handler.LastRequestBody);
        Assert.Contains("name=store_id", handler.LastRequestBody);
    }
}
