using System.Text.Json.Serialization;

namespace Udc.Client.Models;

// ---- accounts --------------------------------------------------------------------------------

/// <summary>One row of <c>GET /api/mobile/wa_accounts_list</c>. Credentials (access token, app
/// secret) are write-only server-side and never appear here - see waAdmin.ts.</summary>
public sealed class WaAccount
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }

    [JsonPropertyName("store_name")]
    public string? StoreName { get; set; }

    [JsonPropertyName("account_name")]
    public string AccountName { get; set; } = "";

    [JsonPropertyName("waba_id")]
    public string WabaId { get; set; } = "";

    [JsonPropertyName("phone_number_id")]
    public string PhoneNumberId { get; set; } = "";

    [JsonPropertyName("sender_display_number")]
    public string? SenderDisplayNumber { get; set; }

    [JsonPropertyName("app_id")]
    public string? AppId { get; set; }

    [JsonPropertyName("webhook_verify_token")]
    public string? WebhookVerifyToken { get; set; }

    [JsonPropertyName("api_version")]
    public string ApiVersion { get; set; } = "";

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }
}

public sealed class WaAccountsListResult
{
    [JsonPropertyName("accounts")]
    public List<WaAccount> Accounts { get; set; } = new();

    [JsonPropertyName("stores")]
    public List<StoreOption> Stores { get; set; } = new();

    [JsonPropertyName("table_missing")]
    public bool TableMissing { get; set; }
}

/// <summary>Body for <c>POST /api/mobile/wa_account_save</c>. Leave <see cref="AccessToken"/> /
/// <see cref="AppSecret"/> blank on an update to keep the stored value unchanged.</summary>
public sealed class SaveWaAccountRequest
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }

    [JsonPropertyName("account_name")]
    public string AccountName { get; set; } = "";

    [JsonPropertyName("waba_id")]
    public string WabaId { get; set; } = "";

    [JsonPropertyName("phone_number_id")]
    public string PhoneNumberId { get; set; } = "";

    [JsonPropertyName("sender_display_number")]
    public string SenderDisplayNumber { get; set; } = "";

    [JsonPropertyName("app_id")]
    public string AppId { get; set; } = "";

    [JsonPropertyName("webhook_verify_token")]
    public string WebhookVerifyToken { get; set; } = "";

    [JsonPropertyName("api_version")]
    public string ApiVersion { get; set; } = "";

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = "";

    [JsonPropertyName("app_secret")]
    public string AppSecret { get; set; } = "";
}

public sealed class SaveWaAccountResult
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}

public sealed class IdRequest
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}

// ---- templates ------------------------------------------------------------------------------

/// <summary>One row of <c>GET /api/mobile/wa_templates_list</c> (any channel - SMS/WhatsApp/Email).</summary>
public sealed class WaTemplate
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("template_key")]
    public string TemplateKey { get; set; } = "";

    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [JsonPropertyName("subject")]
    public string? Subject { get; set; }

    [JsonPropertyName("body")]
    public string Body { get; set; } = "";

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }

    [JsonPropertyName("provider_template_name")]
    public string? ProviderTemplateName { get; set; }

    [JsonPropertyName("language")]
    public string? Language { get; set; }
}

public sealed class WaTemplatesListResult
{
    [JsonPropertyName("templates")]
    public List<WaTemplate> Templates { get; set; } = new();

    [JsonPropertyName("known_variables")]
    public List<string> KnownVariables { get; set; } = new();
}

public sealed class SaveWaTemplateRequest
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("template_key")]
    public string TemplateKey { get; set; } = "";

    [JsonPropertyName("channel")]
    public string Channel { get; set; } = "WhatsApp";

    [JsonPropertyName("subject")]
    public string Subject { get; set; } = "";

    [JsonPropertyName("body")]
    public string Body { get; set; } = "";

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;
}

public sealed class SaveWaTemplateResult
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}

/// <summary>Lightweight {id, template_key} lookup, as returned by the marketing/campaign list
/// endpoints (distinct from the full <see cref="WaTemplate"/> row).</summary>
public sealed class WaTemplateOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("template_key")]
    public string TemplateKey { get; set; } = "";
}

// ---- analytics ------------------------------------------------------------------------------

public sealed class WaCounters
{
    [JsonPropertyName("queued")]
    public int Queued { get; set; }

    [JsonPropertyName("sent")]
    public int Sent { get; set; }

    [JsonPropertyName("delivered")]
    public int Delivered { get; set; }

    [JsonPropertyName("read")]
    public int Read { get; set; }

    [JsonPropertyName("failed")]
    public int Failed { get; set; }
}

public sealed class WaCampaignStat
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("campaign_name")]
    public string CampaignName { get; set; } = "";

    [JsonPropertyName("recipients")]
    public int Recipients { get; set; }

    [JsonPropertyName("sent")]
    public int Sent { get; set; }

    [JsonPropertyName("delivered")]
    public int Delivered { get; set; }

    [JsonPropertyName("read")]
    public int Read { get; set; }

    [JsonPropertyName("failed")]
    public int Failed { get; set; }
}

public sealed class WaAnalyticsResult
{
    [JsonPropertyName("date_from")]
    public string DateFrom { get; set; } = "";

    [JsonPropertyName("date_to")]
    public string DateTo { get; set; } = "";

    [JsonPropertyName("queue_missing")]
    public bool QueueMissing { get; set; }

    [JsonPropertyName("counters")]
    public WaCounters Counters { get; set; } = new();

    [JsonPropertyName("delivery_rate")]
    public decimal DeliveryRate { get; set; }

    [JsonPropertyName("read_rate")]
    public decimal ReadRate { get; set; }

    [JsonPropertyName("failure_rate")]
    public decimal FailureRate { get; set; }

    [JsonPropertyName("campaign_stats")]
    public List<WaCampaignStat> CampaignStats { get; set; } = new();
}

// ---- marketing automation rules ---------------------------------------------------------------

public sealed class WaSegment
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("label")]
    public string Label { get; set; } = "";
}

public sealed class WaMarketingRule
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("rule_name")]
    public string RuleName { get; set; } = "";

    [JsonPropertyName("segment_key")]
    public string SegmentKey { get; set; } = "";

    [JsonPropertyName("template_id")]
    public int TemplateId { get; set; }

    [JsonPropertyName("template_key")]
    public string? TemplateKey { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }

    [JsonPropertyName("store_name")]
    public string? StoreName { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }
}

public sealed class WaMarketingRulesListResult
{
    [JsonPropertyName("segments")]
    public List<WaSegment> Segments { get; set; } = new();

    [JsonPropertyName("rules")]
    public List<WaMarketingRule> Rules { get; set; } = new();

    [JsonPropertyName("templates")]
    public List<WaTemplateOption> Templates { get; set; } = new();

    [JsonPropertyName("stores")]
    public List<StoreOption> Stores { get; set; } = new();

    [JsonPropertyName("table_missing")]
    public bool TableMissing { get; set; }
}

public sealed class SaveMarketingRuleRequest
{
    [JsonPropertyName("rule_name")]
    public string RuleName { get; set; } = "";

    [JsonPropertyName("segment_key")]
    public string SegmentKey { get; set; } = "";

    [JsonPropertyName("template_id")]
    public int TemplateId { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }
}

public sealed class SaveMarketingRuleResult
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}

// ---- rate list ------------------------------------------------------------------------------

public sealed class PriceListOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("price_list_name")]
    public string PriceListName { get; set; } = "";
}

public sealed class PriceListsResult
{
    [JsonPropertyName("price_lists")]
    public List<PriceListOption> PriceLists { get; set; } = new();
}

public sealed class SendRateListRequest
{
    [JsonPropertyName("customer_id")]
    public int CustomerId { get; set; }

    [JsonPropertyName("price_list_id")]
    public int PriceListId { get; set; }
}

public sealed class SendRateListResult
{
    [JsonPropertyName("sent")]
    public bool Sent { get; set; }
}

// ---- inbox (template reference for a reply composer) -----------------------------------------

public sealed class WaInboxTemplate
{
    [JsonPropertyName("template_key")]
    public string TemplateKey { get; set; } = "";

    [JsonPropertyName("body")]
    public string Body { get; set; } = "";

    [JsonPropertyName("provider_template_name")]
    public string? ProviderTemplateName { get; set; }
}

public sealed class WaInboxTemplatesResult
{
    [JsonPropertyName("templates")]
    public List<WaInboxTemplate> Templates { get; set; } = new();
}

// ---- campaigns ------------------------------------------------------------------------------

public sealed class WaCampaign
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("campaign_name")]
    public string CampaignName { get; set; } = "";

    [JsonPropertyName("segment_key")]
    public string SegmentKey { get; set; } = "";

    [JsonPropertyName("template_key")]
    public string? TemplateKey { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("recipient_count")]
    public int RecipientCount { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }
}

public sealed class WaCampaignsListResult
{
    [JsonPropertyName("segments")]
    public List<WaSegment> Segments { get; set; } = new();

    [JsonPropertyName("templates")]
    public List<WaTemplateOption> Templates { get; set; } = new();

    [JsonPropertyName("store_options")]
    public List<StoreOption> StoreOptions { get; set; } = new();

    [JsonPropertyName("campaigns")]
    public List<WaCampaign> Campaigns { get; set; } = new();

    [JsonPropertyName("table_missing")]
    public bool TableMissing { get; set; }
}

public sealed class WaCampaignRecipient
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = "";

    [JsonPropertyName("mobile")]
    public string Mobile { get; set; } = "";
}

public sealed class WaCampaignPreviewResult
{
    [JsonPropertyName("recipients")]
    public List<WaCampaignRecipient> Recipients { get; set; } = new();
}

public sealed class WaCampaignSendResult
{
    [JsonPropertyName("campaign_id")]
    public int? CampaignId { get; set; }

    [JsonPropertyName("queued")]
    public int Queued { get; set; }

    [JsonPropertyName("skipped")]
    public int Skipped { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";
}
