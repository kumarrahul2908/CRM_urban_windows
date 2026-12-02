using System.Text.Json.Serialization;

namespace Udc.Client.Models;

// ---- users ---------------------------------------------------------------------------------

/// <summary>One row of <c>GET /api/mobile/admin_users_list</c>.</summary>
public sealed class AdminUser
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = "";

    [JsonPropertyName("username")]
    public string Username { get; set; } = "";

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("mobile")]
    public string? Mobile { get; set; }

    [JsonPropertyName("employee_code")]
    public string? EmployeeCode { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }

    [JsonPropertyName("store_name")]
    public string? StoreName { get; set; }

    [JsonPropertyName("workshop_id")]
    public int? WorkshopId { get; set; }

    [JsonPropertyName("workshop_name")]
    public string? WorkshopName { get; set; }

    [JsonPropertyName("role_id")]
    public int RoleId { get; set; }

    [JsonPropertyName("role_name")]
    public string RoleName { get; set; } = "";
}

public sealed class RoleOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("role_name")]
    public string RoleName { get; set; } = "";
}

/// <summary>Distinct from <see cref="WorkshopOption"/> (which binds to a "name" JSON key) - the
/// admin lookups bundle uses "workshop_name".</summary>
public sealed class AdminWorkshopOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("workshop_name")]
    public string WorkshopName { get; set; } = "";
}

public sealed class AdminUsersListResult
{
    [JsonPropertyName("users")]
    public List<AdminUser> Users { get; set; } = new();

    [JsonPropertyName("roles")]
    public List<RoleOption> Roles { get; set; } = new();

    [JsonPropertyName("stores")]
    public List<StoreOption> Stores { get; set; } = new();

    [JsonPropertyName("workshops")]
    public List<AdminWorkshopOption> Workshops { get; set; } = new();
}

/// <summary>Body for <c>POST /api/mobile/admin_user_create</c> / <c>admin_user_update</c> (same
/// handler server-side - see admin.ts saveUser()). Leave <see cref="Password"/> blank on an update
/// to keep the current password.</summary>
public sealed class SaveUserRequest
{
    [JsonPropertyName("user_id")]
    public int? UserId { get; set; }

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = "";

    [JsonPropertyName("username")]
    public string Username { get; set; } = "";

    [JsonPropertyName("email")]
    public string Email { get; set; } = "";

    [JsonPropertyName("mobile")]
    public string Mobile { get; set; } = "";

    [JsonPropertyName("employee_code")]
    public string EmployeeCode { get; set; } = "";

    [JsonPropertyName("role_id")]
    public int RoleId { get; set; }

    [JsonPropertyName("store_id")]
    public int? StoreId { get; set; }

    [JsonPropertyName("workshop_id")]
    public int? WorkshopId { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("password")]
    public string Password { get; set; } = "";
}

public sealed class SaveUserResult
{
    [JsonPropertyName("user_id")]
    public int UserId { get; set; }
}

public sealed class ToggleUserActiveRequest
{
    [JsonPropertyName("user_id")]
    public int UserId { get; set; }
}

public sealed class ToggleUserActiveResult
{
    [JsonPropertyName("user_id")]
    public int UserId { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }
}

// ---- business settings ---------------------------------------------------------------------

/// <summary>Mirrors the exact key set/types <c>GET /api/mobile/admin_settings_get</c> returns (see
/// admin.ts SETTINGS_KEYS/CHECKBOX_KEYS) - every value is a JSON string except the two checkbox
/// settings, which are JSON booleans.</summary>
public sealed class AdminSettings
{
    [JsonPropertyName("business_name")]
    public string BusinessName { get; set; } = "";

    [JsonPropertyName("address")]
    public string Address { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("whatsapp")]
    public string Whatsapp { get; set; } = "";

    [JsonPropertyName("email")]
    public string Email { get; set; } = "";

    [JsonPropertyName("gstin")]
    public string Gstin { get; set; } = "";

    [JsonPropertyName("opening_time")]
    public string OpeningTime { get; set; } = "";

    [JsonPropertyName("closing_time")]
    public string ClosingTime { get; set; } = "";

    [JsonPropertyName("invoice_prefix")]
    public string InvoicePrefix { get; set; } = "";

    [JsonPropertyName("order_prefix")]
    public string OrderPrefix { get; set; } = "";

    [JsonPropertyName("barcode_prefix")]
    public string BarcodePrefix { get; set; } = "";

    [JsonPropertyName("currency_symbol")]
    public string CurrencySymbol { get; set; } = "";

    [JsonPropertyName("delivery_charge_default")]
    public string DeliveryChargeDefault { get; set; } = "";

    [JsonPropertyName("max_counter_discount_percent")]
    public string MaxCounterDiscountPercent { get; set; } = "";

    [JsonPropertyName("default_due_days")]
    public string DefaultDueDays { get; set; } = "";

    [JsonPropertyName("allow_overpayment")]
    public bool AllowOverpayment { get; set; }

    [JsonPropertyName("short_order_code_enabled")]
    public bool ShortOrderCodeEnabled { get; set; }

    [JsonPropertyName("short_order_code_prefix")]
    public string ShortOrderCodePrefix { get; set; } = "";

    [JsonPropertyName("short_order_code_digits")]
    public string ShortOrderCodeDigits { get; set; } = "";

    [JsonPropertyName("password_reset_wa_template")]
    public string PasswordResetWaTemplate { get; set; } = "";

    [JsonPropertyName("password_reset_wa_language")]
    public string PasswordResetWaLanguage { get; set; } = "";
}

public sealed class StorePrefixOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("store_name")]
    public string StoreName { get; set; } = "";

    [JsonPropertyName("code_prefix")]
    public string? CodePrefix { get; set; }
}

public sealed class AdminSettingsGetResult
{
    [JsonPropertyName("settings")]
    public AdminSettings Settings { get; set; } = new();

    [JsonPropertyName("logo_url")]
    public string? LogoUrl { get; set; }

    [JsonPropertyName("stores")]
    public List<StorePrefixOption> Stores { get; set; } = new();
}

public sealed class StorePrefixUpdate
{
    [JsonPropertyName("store_id")]
    public int StoreId { get; set; }

    [JsonPropertyName("code_prefix")]
    public string CodePrefix { get; set; } = "";
}

/// <summary>Body for <c>POST /api/mobile/admin_settings_save</c> - every settings key is always
/// sent (a key the server doesn't see is simply left unchanged, but the checkbox keys are OFF
/// unless present - see admin.ts) so a save from this form always reflects exactly what's on
/// screen.</summary>
public sealed class SaveSettingsRequest
{
    [JsonPropertyName("business_name")]
    public string BusinessName { get; set; } = "";

    [JsonPropertyName("address")]
    public string Address { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("whatsapp")]
    public string Whatsapp { get; set; } = "";

    [JsonPropertyName("email")]
    public string Email { get; set; } = "";

    [JsonPropertyName("gstin")]
    public string Gstin { get; set; } = "";

    [JsonPropertyName("opening_time")]
    public string OpeningTime { get; set; } = "";

    [JsonPropertyName("closing_time")]
    public string ClosingTime { get; set; } = "";

    [JsonPropertyName("invoice_prefix")]
    public string InvoicePrefix { get; set; } = "";

    [JsonPropertyName("order_prefix")]
    public string OrderPrefix { get; set; } = "";

    [JsonPropertyName("barcode_prefix")]
    public string BarcodePrefix { get; set; } = "";

    [JsonPropertyName("currency_symbol")]
    public string CurrencySymbol { get; set; } = "";

    [JsonPropertyName("delivery_charge_default")]
    public string DeliveryChargeDefault { get; set; } = "";

    [JsonPropertyName("max_counter_discount_percent")]
    public string MaxCounterDiscountPercent { get; set; } = "";

    [JsonPropertyName("default_due_days")]
    public string DefaultDueDays { get; set; } = "";

    [JsonPropertyName("allow_overpayment")]
    public bool AllowOverpayment { get; set; }

    [JsonPropertyName("short_order_code_enabled")]
    public bool ShortOrderCodeEnabled { get; set; }

    [JsonPropertyName("short_order_code_prefix")]
    public string ShortOrderCodePrefix { get; set; } = "";

    [JsonPropertyName("short_order_code_digits")]
    public string ShortOrderCodeDigits { get; set; } = "";

    [JsonPropertyName("password_reset_wa_template")]
    public string PasswordResetWaTemplate { get; set; } = "";

    [JsonPropertyName("password_reset_wa_language")]
    public string PasswordResetWaLanguage { get; set; } = "";

    [JsonPropertyName("store_prefixes")]
    public List<StorePrefixUpdate> StorePrefixes { get; set; } = new();
}

public sealed class SavedResult
{
    [JsonPropertyName("saved")]
    public bool Saved { get; set; }
}

public sealed class LogoUploadResult
{
    [JsonPropertyName("logo_url")]
    public string? LogoUrl { get; set; }
}

public sealed class DeletedResult
{
    [JsonPropertyName("deleted")]
    public bool Deleted { get; set; }
}

// ---- print settings -------------------------------------------------------------------------

public sealed class TagPrintConfig
{
    [JsonPropertyName("tag_width_mm")]
    public decimal TagWidthMm { get; set; }

    [JsonPropertyName("tag_height_mm")]
    public decimal TagHeightMm { get; set; }

    [JsonPropertyName("tag_unit")]
    public string TagUnit { get; set; } = "in";

    [JsonPropertyName("tag_printer_name")]
    public string TagPrinterName { get; set; } = "";
}

public sealed class InvoicePrintConfig
{
    [JsonPropertyName("invoice_printer_type")]
    public string InvoicePrinterType { get; set; } = "laser";

    [JsonPropertyName("invoice_width_mm")]
    public decimal InvoiceWidthMm { get; set; }

    [JsonPropertyName("invoice_height_mm")]
    public decimal? InvoiceHeightMm { get; set; }

    [JsonPropertyName("invoice_paper_size")]
    public string InvoicePaperSize { get; set; } = "a4";

    [JsonPropertyName("invoice_unit")]
    public string InvoiceUnit { get; set; } = "mm";

    [JsonPropertyName("invoice_printer_name")]
    public string InvoicePrinterName { get; set; } = "";
}

public sealed class DeliveryPrintConfig
{
    [JsonPropertyName("delivery_printer_type")]
    public string DeliveryPrinterType { get; set; } = "thermal";

    [JsonPropertyName("delivery_width_mm")]
    public decimal DeliveryWidthMm { get; set; }

    [JsonPropertyName("delivery_height_mm")]
    public decimal? DeliveryHeightMm { get; set; }

    [JsonPropertyName("delivery_paper_size")]
    public string DeliveryPaperSize { get; set; } = "80mm";

    [JsonPropertyName("delivery_unit")]
    public string DeliveryUnit { get; set; } = "mm";

    [JsonPropertyName("delivery_printer_name")]
    public string DeliveryPrinterName { get; set; } = "";
}

public sealed class PrintSettingsGetResult
{
    [JsonPropertyName("store_id")]
    public int StoreId { get; set; }

    [JsonPropertyName("stores")]
    public List<StoreOption> Stores { get; set; } = new();

    [JsonPropertyName("tag")]
    public TagPrintConfig Tag { get; set; } = new();

    [JsonPropertyName("invoice")]
    public InvoicePrintConfig Invoice { get; set; } = new();

    [JsonPropertyName("delivery")]
    public DeliveryPrintConfig Delivery { get; set; } = new();
}

/// <summary>Body for <c>POST /api/mobile/admin_print_settings_save</c> - one request per section
/// (<see cref="Form"/> = "tag" | "invoice" | "delivery"); unused fields for the other two sections
/// are simply omitted by <c>JsonContent</c> serialization (they stay null).</summary>
public sealed class SavePrintSettingsRequest
{
    [JsonPropertyName("store_id")]
    public int StoreId { get; set; }

    [JsonPropertyName("form")]
    public string Form { get; set; } = "";

    [JsonPropertyName("tag_unit")]
    public string? TagUnit { get; set; }

    [JsonPropertyName("tag_width")]
    public decimal? TagWidth { get; set; }

    [JsonPropertyName("tag_height")]
    public decimal? TagHeight { get; set; }

    [JsonPropertyName("tag_printer_name")]
    public string? TagPrinterName { get; set; }

    [JsonPropertyName("invoice_printer_type")]
    public string? InvoicePrinterType { get; set; }

    [JsonPropertyName("invoice_unit")]
    public string? InvoiceUnit { get; set; }

    [JsonPropertyName("invoice_width")]
    public decimal? InvoiceWidth { get; set; }

    [JsonPropertyName("invoice_height")]
    public decimal? InvoiceHeight { get; set; }

    [JsonPropertyName("invoice_paper_size")]
    public string? InvoicePaperSize { get; set; }

    [JsonPropertyName("invoice_printer_name")]
    public string? InvoicePrinterName { get; set; }

    [JsonPropertyName("delivery_printer_type")]
    public string? DeliveryPrinterType { get; set; }

    [JsonPropertyName("delivery_unit")]
    public string? DeliveryUnit { get; set; }

    [JsonPropertyName("delivery_width")]
    public decimal? DeliveryWidth { get; set; }

    [JsonPropertyName("delivery_height")]
    public decimal? DeliveryHeight { get; set; }

    [JsonPropertyName("delivery_paper_size")]
    public string? DeliveryPaperSize { get; set; }

    [JsonPropertyName("delivery_printer_name")]
    public string? DeliveryPrinterName { get; set; }
}
