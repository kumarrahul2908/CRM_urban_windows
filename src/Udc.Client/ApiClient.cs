using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Udc.Client.Models;

namespace Udc.Client;

/// <summary>
/// Thin wrapper over the backend's existing <c>/api/mobile/*</c> REST API - the same API the
/// Android app uses. All business logic stays server-side; this just sends requests and unwraps
/// the <c>{"success":true,"data":...}</c> / <c>{"success":false,"error":{...}}</c> envelope.
/// </summary>
public sealed class ApiClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public string? BearerToken { get; set; }

    public ApiClient(string baseUrl) : this(baseUrl, new HttpClientHandler())
    {
    }

    /// <summary>Test hook: inject a fake <see cref="HttpMessageHandler"/> instead of hitting the network.</summary>
    public ApiClient(string baseUrl, HttpMessageHandler handler)
    {
        _http = new HttpClient(handler) { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(20) };
    }

    private void ApplyAuth(HttpRequestMessage req)
    {
        if (!string.IsNullOrEmpty(BearerToken))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", BearerToken);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, path);
        ApplyAuth(req);
        if (body is not null) req.Content = JsonContent.Create(body, options: JsonOptions);
        return await SendAndParseAsync<T>(req, ct);
    }

    /// <summary>POSTs a <c>multipart/form-data</c> body - the only shape the mobile API's upload
    /// routes (logo, campaign media) accept. <paramref name="file"/> is omitted (no "media"/"image"
    /// part at all) when null, same as submitting the form with no file chosen.</summary>
    private async Task<T> SendMultipartAsync<T>(string path, IReadOnlyList<(string Key, string Value)> fields, (string FieldName, string FileName, byte[] Bytes)? file, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, path);
        ApplyAuth(req);
        var content = new MultipartFormDataContent();
        foreach (var (key, value) in fields) content.Add(new StringContent(value), key);
        if (file is { } f) content.Add(new ByteArrayContent(f.Bytes), f.FieldName, f.FileName);
        req.Content = content;
        return await SendAndParseAsync<T>(req, ct);
    }

    private async Task<T> SendAndParseAsync<T>(HttpRequestMessage req, CancellationToken ct)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await _http.SendAsync(req, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException("network_error", "Could not reach the local server. Is it still running?", ex);
        }

        var json = await resp.Content.ReadAsStringAsync(ct);
        ApiEnvelope<T>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<ApiEnvelope<T>>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new ApiException("bad_response", $"Unexpected response from server (HTTP {(int)resp.StatusCode}).", ex);
        }

        if (envelope is null)
            throw new ApiException("bad_response", $"Empty response from server (HTTP {(int)resp.StatusCode}).");
        if (!envelope.Success)
            throw new ApiException(envelope.Error?.Code ?? "unknown_error", envelope.Error?.Message ?? "Unknown error.");
        if (resp.StatusCode == HttpStatusCode.NoContent || envelope.Data is null)
            return default!;
        return envelope.Data;
    }

    public Task<LoginResult> LoginAsync(string username, string password, string deviceName, CancellationToken ct = default) =>
        SendAsync<LoginResult>(HttpMethod.Post, "/api/mobile/login", new
        {
            username,
            password,
            device_name = deviceName,
            device_id = Environment.MachineName,
        }, ct);

    public Task LogoutAsync(CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "/api/mobile/logout", null, ct);

    public Task<MeResult> GetMeAsync(CancellationToken ct = default) =>
        SendAsync<MeResult>(HttpMethod.Get, "/api/mobile/me", null, ct);

    public Task<DashboardSummary> GetDashboardSummaryAsync(CancellationToken ct = default) =>
        SendAsync<DashboardSummary>(HttpMethod.Get, "/api/mobile/dashboard_summary", null, ct);

    private static string BuildQuery(params (string Key, string? Value)[] parms)
    {
        var parts = parms.Where(p => !string.IsNullOrEmpty(p.Value)).Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value!)}");
        var qs = string.Join("&", parts);
        return qs.Length > 0 ? "?" + qs : "";
    }

    // ---- customers ---------------------------------------------------------------------------

    public Task<CustomerListResult> GetCustomersAsync(string search = "", int page = 1, CancellationToken ct = default) =>
        SendAsync<CustomerListResult>(HttpMethod.Get, "/api/mobile/customers_list" + BuildQuery(("q", search), ("page", page.ToString())), null, ct);

    public Task<CustomerDetailResult> GetCustomerDetailAsync(int id, CancellationToken ct = default) =>
        SendAsync<CustomerDetailResult>(HttpMethod.Get, "/api/mobile/customers_detail" + BuildQuery(("id", id.ToString())), null, ct);

    public Task<CreateCustomerResult> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default) =>
        SendAsync<CreateCustomerResult>(HttpMethod.Post, "/api/mobile/customers_create", request, ct);

    public Task<CustomerEditDetailResult> GetCustomerEditDetailAsync(int id, CancellationToken ct = default) =>
        SendAsync<CustomerEditDetailResult>(HttpMethod.Get, "/api/mobile/customers_edit_detail" + BuildQuery(("id", id.ToString())), null, ct);

    public Task<UpdateCustomerResult> UpdateCustomerAsync(UpdateCustomerRequest request, CancellationToken ct = default) =>
        SendAsync<UpdateCustomerResult>(HttpMethod.Post, "/api/mobile/customers_update", request, ct);

    public Task<CustomerHistoryResult> GetCustomerHistoryAsync(int customerId, CancellationToken ct = default) =>
        SendAsync<CustomerHistoryResult>(HttpMethod.Get, "/api/mobile/customer_history" + BuildQuery(("id", customerId.ToString())), null, ct);

    // ---- orders --------------------------------------------------------------------------------

    public Task<OrderListResult> GetOrdersAsync(string search = "", int page = 1, CancellationToken ct = default) =>
        SendAsync<OrderListResult>(HttpMethod.Get, "/api/mobile/orders_list" + BuildQuery(("q", search), ("page", page.ToString())), null, ct);

    public Task<OrderDetailResult> GetOrderDetailAsync(int id, CancellationToken ct = default) =>
        SendAsync<OrderDetailResult>(HttpMethod.Get, "/api/mobile/orders_detail" + BuildQuery(("id", id.ToString())), null, ct);

    public Task<PaymentTypesResult> GetPaymentTypesAsync(CancellationToken ct = default) =>
        SendAsync<PaymentTypesResult>(HttpMethod.Get, "/api/mobile/payments_list", null, ct);

    public Task<RecordPaymentResult> RecordPaymentAsync(RecordPaymentRequest request, CancellationToken ct = default) =>
        SendAsync<RecordPaymentResult>(HttpMethod.Post, "/api/mobile/orders_record_payment", request, ct);

    // ---- POS / order creation -----------------------------------------------------------------

    public Task<ProductsResult> GetProductsAsync(int customerId, string search = "", int perPage = 300, CancellationToken ct = default) =>
        SendAsync<ProductsResult>(HttpMethod.Get, "/api/mobile/products" + BuildQuery(("customer_id", customerId.ToString()), ("q", search), ("per_page", perPage.ToString())), null, ct);

    public Task<PosCustomerSummary> GetPosCustomerSummaryAsync(int customerId, CancellationToken ct = default) =>
        SendAsync<PosCustomerSummary>(HttpMethod.Get, "/api/mobile/pos_customer_summary" + BuildQuery(("customer_id", customerId.ToString())), null, ct);

    public async Task<List<UrgentLevel>> GetUrgentLevelsAsync(CancellationToken ct = default) =>
        (await SendAsync<UrgentLevelsResult>(HttpMethod.Get, "/api/mobile/urgent_levels", null, ct)).UrgentLevels;

    public async Task<List<BrandOption>> GetBrandsAsync(CancellationToken ct = default) =>
        (await SendAsync<BrandsResult>(HttpMethod.Get, "/api/mobile/pos_brands", null, ct)).Brands;

    public async Task<List<ColorOption>> GetColorsAsync(CancellationToken ct = default) =>
        (await SendAsync<ColorsResult>(HttpMethod.Get, "/api/mobile/pos_colors", null, ct)).Colors;

    public Task<PosAvailableStoresResult> GetAvailableStoresAsync(CancellationToken ct = default) =>
        SendAsync<PosAvailableStoresResult>(HttpMethod.Get, "/api/mobile/pos_available_stores", null, ct);

    public Task<CreateOrderResult> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default) =>
        SendAsync<CreateOrderResult>(HttpMethod.Post, "/api/mobile/pos_orders_create", request, ct);

    public Task<CreateLaundryOrderResult> CreateLaundryOrderAsync(CreateLaundryOrderRequest request, CancellationToken ct = default) =>
        SendAsync<CreateLaundryOrderResult>(HttpMethod.Post, "/api/mobile/laundry_orders_create", request, ct);

    // ---- workshop -------------------------------------------------------------------------------

    public Task<WorkshopQueueResult> GetWorkshopQueueAsync(string order = "", string status = "", int page = 1, CancellationToken ct = default) =>
        SendAsync<WorkshopQueueResult>(HttpMethod.Get, "/api/mobile/workshop_queue" + BuildQuery(("order", order), ("status", status), ("page", page.ToString())), null, ct);

    public Task<WorkshopActionResult> SendWorkshopItemActionAsync(WorkshopItemActionRequest request, CancellationToken ct = default) =>
        SendAsync<WorkshopActionResult>(HttpMethod.Post, "/api/mobile/workshop_action", request, ct);

    public Task<WorkshopActionResult> CreateChallanAsync(CreateChallanRequest request, CancellationToken ct = default) =>
        SendAsync<WorkshopActionResult>(HttpMethod.Post, "/api/mobile/workshop_action", request, ct);

    public Task<WorkshopActionResult> CreateLaundryChallanAsync(CreateLaundryChallanRequest request, CancellationToken ct = default) =>
        SendAsync<WorkshopActionResult>(HttpMethod.Post, "/api/mobile/workshop_action", request, ct);

    public Task<WorkshopScheduleResult> GetWorkshopScheduleAsync(CancellationToken ct = default) =>
        SendAsync<WorkshopScheduleResult>(HttpMethod.Get, "/api/mobile/workshop_schedule", null, ct);

    public Task<WorkshopReportResult> GetWorkshopReportAsync(string period = "week", int? storeId = null, string from = "", string to = "", CancellationToken ct = default) =>
        SendAsync<WorkshopReportResult>(HttpMethod.Get, "/api/mobile/workshop_report" + BuildQuery(
            ("period", period), ("store_id", storeId?.ToString() ?? ""), ("from", from), ("to", to)), null, ct);

    public Task<WorkshopBillingListResult> GetWorkshopBillingListAsync(string status = "", CancellationToken ct = default) =>
        SendAsync<WorkshopBillingListResult>(HttpMethod.Get, "/api/mobile/workshop_billing_list" + BuildQuery(("status", status)), null, ct);

    public Task<WorkshopBillingDetailResult> GetWorkshopBillingDetailAsync(int id, CancellationToken ct = default) =>
        SendAsync<WorkshopBillingDetailResult>(HttpMethod.Get, "/api/mobile/workshop_billing_detail" + BuildQuery(("id", id.ToString())), null, ct);

    public Task<GenerateWorkshopBillResult> GenerateWorkshopBillAsync(GenerateWorkshopBillRequest request, CancellationToken ct = default) =>
        SendAsync<GenerateWorkshopBillResult>(HttpMethod.Post, "/api/mobile/workshop_billing_generate", request, ct);

    public Task<MarkWorkshopBillPaidResult> MarkWorkshopBillPaidAsync(MarkWorkshopBillPaidRequest request, CancellationToken ct = default) =>
        SendAsync<MarkWorkshopBillPaidResult>(HttpMethod.Post, "/api/mobile/workshop_billing_mark_paid", request, ct);

    // ---- barcode --------------------------------------------------------------------------------

    public Task<BarcodeLookupResult> LookupBarcodeAsync(string barcode, CancellationToken ct = default) =>
        SendAsync<BarcodeLookupResult>(HttpMethod.Get, "/api/mobile/barcode_lookup" + BuildQuery(("barcode", barcode)), null, ct);

    // ---- reports --------------------------------------------------------------------------------

    public Task<ReportsSummaryResult> GetReportsSummaryAsync(string dateFrom = "", string dateTo = "", CancellationToken ct = default) =>
        SendAsync<ReportsSummaryResult>(HttpMethod.Get, "/api/mobile/reports_summary" + BuildQuery(("date_from", dateFrom), ("date_to", dateTo)), null, ct);

    public Task<OutstandingListResult> GetOutstandingListAsync(string customer = "", CancellationToken ct = default) =>
        SendAsync<OutstandingListResult>(HttpMethod.Get, "/api/mobile/outstanding_list" + BuildQuery(("customer", customer)), null, ct);

    public Task<DailyCollectionResult> GetDailyCollectionAsync(string date = "", CancellationToken ct = default) =>
        SendAsync<DailyCollectionResult>(HttpMethod.Get, "/api/mobile/daily_collection" + BuildQuery(("date", date)), null, ct);

    public Task<AuditLogsResult> GetAuditLogsAsync(string module = "", string action = "", string dateFrom = "", string dateTo = "", int page = 1, CancellationToken ct = default) =>
        SendAsync<AuditLogsResult>(HttpMethod.Get, "/api/mobile/audit_logs" + BuildQuery(
            ("module", module), ("action", action), ("date_from", dateFrom), ("date_to", dateTo), ("page", page.ToString()), ("options", "1")), null, ct);

    public Task<DormantCustomersResult> GetDormantCustomersAsync(int minDays = 30, CancellationToken ct = default) =>
        SendAsync<DormantCustomersResult>(HttpMethod.Get, "/api/mobile/dormant_customers" + BuildQuery(("min_days", minDays.ToString())), null, ct);

    // ---- admin: users ---------------------------------------------------------------------------

    public Task<AdminUsersListResult> GetAdminUsersAsync(CancellationToken ct = default) =>
        SendAsync<AdminUsersListResult>(HttpMethod.Get, "/api/mobile/admin_users_list", null, ct);

    public Task<SaveUserResult> CreateUserAsync(SaveUserRequest request, CancellationToken ct = default) =>
        SendAsync<SaveUserResult>(HttpMethod.Post, "/api/mobile/admin_user_create", request, ct);

    public Task<SaveUserResult> UpdateUserAsync(SaveUserRequest request, CancellationToken ct = default) =>
        SendAsync<SaveUserResult>(HttpMethod.Post, "/api/mobile/admin_user_update", request, ct);

    public Task<ToggleUserActiveResult> ToggleUserActiveAsync(int userId, CancellationToken ct = default) =>
        SendAsync<ToggleUserActiveResult>(HttpMethod.Post, "/api/mobile/admin_user_toggle_active", new ToggleUserActiveRequest { UserId = userId }, ct);

    // ---- admin: business settings ----------------------------------------------------------------

    public Task<AdminSettingsGetResult> GetAdminSettingsAsync(CancellationToken ct = default) =>
        SendAsync<AdminSettingsGetResult>(HttpMethod.Get, "/api/mobile/admin_settings_get", null, ct);

    public Task<SavedResult> SaveAdminSettingsAsync(SaveSettingsRequest request, CancellationToken ct = default) =>
        SendAsync<SavedResult>(HttpMethod.Post, "/api/mobile/admin_settings_save", request, ct);

    public Task<LogoUploadResult> UploadLogoAsync(string fileName, byte[] bytes, CancellationToken ct = default) =>
        SendMultipartAsync<LogoUploadResult>("/api/mobile/admin_logo_upload", Array.Empty<(string, string)>(), ("image", fileName, bytes), ct);

    public Task<DeletedResult> DeleteLogoAsync(CancellationToken ct = default) =>
        SendAsync<DeletedResult>(HttpMethod.Post, "/api/mobile/admin_logo_delete", new { }, ct);

    // ---- admin: print settings ------------------------------------------------------------------

    public Task<PrintSettingsGetResult> GetPrintSettingsAsync(int? storeId = null, CancellationToken ct = default) =>
        SendAsync<PrintSettingsGetResult>(HttpMethod.Get, "/api/mobile/admin_print_settings_get" + BuildQuery(("store_id", storeId?.ToString())), null, ct);

    public Task<SavedResult> SavePrintSettingsAsync(SavePrintSettingsRequest request, CancellationToken ct = default) =>
        SendAsync<SavedResult>(HttpMethod.Post, "/api/mobile/admin_print_settings_save", request, ct);

    // ---- WhatsApp admin: accounts ----------------------------------------------------------------

    public Task<WaAccountsListResult> GetWaAccountsAsync(CancellationToken ct = default) =>
        SendAsync<WaAccountsListResult>(HttpMethod.Get, "/api/mobile/wa_accounts_list", null, ct);

    public Task<SaveWaAccountResult> SaveWaAccountAsync(SaveWaAccountRequest request, CancellationToken ct = default) =>
        SendAsync<SaveWaAccountResult>(HttpMethod.Post, "/api/mobile/wa_account_save", request, ct);

    public Task<DeletedResult> DeleteWaAccountAsync(int id, CancellationToken ct = default) =>
        SendAsync<DeletedResult>(HttpMethod.Post, "/api/mobile/wa_account_delete", new IdRequest { Id = id }, ct);

    // ---- WhatsApp admin: templates ---------------------------------------------------------------

    public Task<WaTemplatesListResult> GetWaTemplatesAsync(CancellationToken ct = default) =>
        SendAsync<WaTemplatesListResult>(HttpMethod.Get, "/api/mobile/wa_templates_list", null, ct);

    public Task<SaveWaTemplateResult> SaveWaTemplateAsync(SaveWaTemplateRequest request, CancellationToken ct = default) =>
        SendAsync<SaveWaTemplateResult>(HttpMethod.Post, "/api/mobile/wa_template_save", request, ct);

    public Task<DeletedResult> DeleteWaTemplateAsync(int id, CancellationToken ct = default) =>
        SendAsync<DeletedResult>(HttpMethod.Post, "/api/mobile/wa_template_delete", new IdRequest { Id = id }, ct);

    // ---- WhatsApp admin: analytics ---------------------------------------------------------------

    public Task<WaAnalyticsResult> GetWaAnalyticsAsync(string dateFrom = "", string dateTo = "", CancellationToken ct = default) =>
        SendAsync<WaAnalyticsResult>(HttpMethod.Get, "/api/mobile/wa_analytics" + BuildQuery(("date_from", dateFrom), ("date_to", dateTo)), null, ct);

    // ---- WhatsApp admin: marketing automation rules ----------------------------------------------

    public Task<WaMarketingRulesListResult> GetWaMarketingRulesAsync(CancellationToken ct = default) =>
        SendAsync<WaMarketingRulesListResult>(HttpMethod.Get, "/api/mobile/wa_marketing_rules_list", null, ct);

    public Task<SaveMarketingRuleResult> SaveMarketingRuleAsync(SaveMarketingRuleRequest request, CancellationToken ct = default) =>
        SendAsync<SaveMarketingRuleResult>(HttpMethod.Post, "/api/mobile/wa_marketing_rule_save", request, ct);

    public Task ToggleMarketingRuleAsync(int id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "/api/mobile/wa_marketing_rule_toggle", new IdRequest { Id = id }, ct);

    // ---- WhatsApp admin: rate list --------------------------------------------------------------

    public Task<PriceListsResult> GetRateListPriceListsAsync(CancellationToken ct = default) =>
        SendAsync<PriceListsResult>(HttpMethod.Get, "/api/mobile/wa_rate_list_price_lists", null, ct);

    public Task<SendRateListResult> SendRateListAsync(SendRateListRequest request, CancellationToken ct = default) =>
        SendAsync<SendRateListResult>(HttpMethod.Post, "/api/mobile/wa_rate_list_send", request, ct);

    // ---- WhatsApp admin: inbox (template reference) ----------------------------------------------

    public Task<WaInboxTemplatesResult> GetWaInboxTemplatesAsync(CancellationToken ct = default) =>
        SendAsync<WaInboxTemplatesResult>(HttpMethod.Get, "/api/mobile/wa_inbox_templates", null, ct);

    // ---- WhatsApp admin: campaigns ---------------------------------------------------------------

    public Task<WaCampaignsListResult> GetWaCampaignsAsync(CancellationToken ct = default) =>
        SendAsync<WaCampaignsListResult>(HttpMethod.Get, "/api/mobile/wa_campaigns_list", null, ct);

    public Task<WaCampaignPreviewResult> PreviewWaCampaignAsync(string segment, int? storeId = null, CancellationToken ct = default) =>
        SendAsync<WaCampaignPreviewResult>(HttpMethod.Get, "/api/mobile/wa_campaign_preview" + BuildQuery(("segment", segment), ("store_id", storeId?.ToString())), null, ct);

    /// <summary><paramref name="media"/> is omitted entirely when null, same as sending the
    /// campaign with no attachment chosen.</summary>
    public Task<WaCampaignSendResult> SendWaCampaignAsync(string campaignName, string segment, int templateId, int? storeId, (string FileName, byte[] Bytes)? media, CancellationToken ct = default)
    {
        var fields = new List<(string, string)>
        {
            ("campaign_name", campaignName),
            ("segment", segment),
            ("template_id", templateId.ToString()),
        };
        if (storeId is int sid) fields.Add(("store_id", sid.ToString()));
        return SendMultipartAsync<WaCampaignSendResult>("/api/mobile/wa_campaign_send", fields, media is { } m ? ("media", m.FileName, m.Bytes) : null, ct);
    }

    public void Dispose() => _http.Dispose();
}
