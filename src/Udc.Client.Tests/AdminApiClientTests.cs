using System.Net;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.Client.Tests;

public class AdminApiClientTests
{
    [Fact]
    public async Task GetAdminUsersAsync_ParsesUsersAndLookups()
    {
        var body = """
        {"success":true,"data":{
          "users":[{"id":1,"full_name":"Rahul","username":"rahul","email":null,"mobile":null,"employee_code":null,
            "is_active":true,"created_at":"2026-01-01 10:00:00","store_id":1,"store_name":"Main","workshop_id":null,
            "workshop_name":null,"role_id":1,"role_name":"Admin"}],
          "roles":[{"id":1,"role_name":"Admin"},{"id":2,"role_name":"Counter"}],
          "stores":[{"id":1,"store_name":"Main"}],
          "workshops":[{"id":1,"workshop_name":"Workshop A"}]}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetAdminUsersAsync();

        Assert.Single(result.Users);
        Assert.Equal("rahul", result.Users[0].Username);
        Assert.Equal("Admin", result.Users[0].RoleName);
        Assert.Equal(2, result.Roles.Count);
        Assert.Equal("Workshop A", result.Workshops[0].WorkshopName);
    }

    [Fact]
    public async Task CreateUserAsync_SendsPayload_ToCreateEndpoint()
    {
        var body = """{"success":true,"data":{"user_id":9}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.CreateUserAsync(new SaveUserRequest { FullName = "Asha", Username = "asha", RoleId = 2, Password = "password1" });

        Assert.Equal(9, result.UserId);
        Assert.Equal("/api/mobile/admin_user_create", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.Contains("\"username\":\"asha\"", handler.LastRequestBody);
    }

    [Fact]
    public async Task UpdateUserAsync_SendsToUpdateEndpoint_AndValidationErrorSurfaces()
    {
        var body = """{"success":false,"error":{"code":"validation_failed","message":"You cannot deactivate your own account while logged in as it."}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.UnprocessableEntity, body));

        var ex = await Assert.ThrowsAsync<ApiException>(() => client.UpdateUserAsync(new SaveUserRequest { UserId = 1, FullName = "Rahul", Username = "rahul", RoleId = 1, IsActive = false }));

        Assert.Equal("validation_failed", ex.Code);
        Assert.Contains("deactivate", ex.Message);
    }

    [Fact]
    public async Task ToggleUserActiveAsync_ParsesNewState()
    {
        var body = """{"success":true,"data":{"user_id":3,"is_active":false}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.ToggleUserActiveAsync(3);

        Assert.False(result.IsActive);
        Assert.Equal("/api/mobile/admin_user_toggle_active", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task GetAdminSettingsAsync_ParsesMixedStringAndBooleanSettings()
    {
        var body = """
        {"success":true,"data":{
          "settings":{"business_name":"Urban Dry Clean","address":"","phone":"","whatsapp":"","email":"","gstin":"",
            "opening_time":"","closing_time":"","invoice_prefix":"INV","order_prefix":"ORD","barcode_prefix":"B",
            "currency_symbol":"Rs.","delivery_charge_default":"50","max_counter_discount_percent":"10","default_due_days":"7",
            "allow_overpayment":true,"short_order_code_enabled":false,"short_order_code_prefix":"Z","short_order_code_digits":"4",
            "password_reset_wa_template":"","password_reset_wa_language":""},
          "logo_url":"/uploads/logo/abc.png",
          "stores":[{"id":1,"store_name":"Main","code_prefix":"M"}]}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetAdminSettingsAsync();

        Assert.Equal("Urban Dry Clean", result.Settings.BusinessName);
        Assert.True(result.Settings.AllowOverpayment);
        Assert.False(result.Settings.ShortOrderCodeEnabled);
        Assert.Equal("4", result.Settings.ShortOrderCodeDigits);
        Assert.Equal("/uploads/logo/abc.png", result.LogoUrl);
        Assert.Equal("M", result.Stores[0].CodePrefix);
    }

    [Fact]
    public async Task SaveAdminSettingsAsync_SendsStorePrefixes()
    {
        var body = """{"success":true,"data":{"saved":true}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.SaveAdminSettingsAsync(new SaveSettingsRequest
        {
            BusinessName = "Shop",
            ShortOrderCodePrefix = "Z",
            StorePrefixes = new List<StorePrefixUpdate> { new() { StoreId = 1, CodePrefix = "Q" } },
        });

        Assert.True(result.Saved);
        Assert.Contains("\"store_prefixes\"", handler.LastRequestBody);
        Assert.Contains("\"code_prefix\":\"Q\"", handler.LastRequestBody);
    }

    [Fact]
    public async Task UploadLogoAsync_SendsMultipartImagePart()
    {
        var body = """{"success":true,"data":{"logo_url":"/uploads/logo/xyz.jpg"}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.UploadLogoAsync("logo.jpg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        Assert.Equal("/uploads/logo/xyz.jpg", result.LogoUrl);
        Assert.Equal("/api/mobile/admin_logo_upload", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.StartsWith("multipart/form-data", handler.LastRequest.Content!.Headers.ContentType!.MediaType + "");
        Assert.Contains("name=image", handler.LastRequestBody);
        Assert.Contains("logo.jpg", handler.LastRequestBody);
    }

    [Fact]
    public async Task DeleteLogoAsync_ParsesDeletedFlag()
    {
        var body = """{"success":true,"data":{"deleted":true}}""";
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.DeleteLogoAsync();

        Assert.True(result.Deleted);
    }

    [Fact]
    public async Task GetPrintSettingsAsync_ParsesTagInvoiceDelivery()
    {
        var body = """
        {"success":true,"data":{
          "store_id":1,"stores":[{"id":1,"store_name":"Main"}],
          "tag":{"tag_width_mm":38.1,"tag_height_mm":78.74,"tag_unit":"in","tag_printer_name":""},
          "invoice":{"invoice_printer_type":"laser","invoice_width_mm":210,"invoice_height_mm":297,"invoice_paper_size":"a4","invoice_unit":"mm","invoice_printer_name":""},
          "delivery":{"delivery_printer_type":"thermal","delivery_width_mm":80,"delivery_height_mm":null,"delivery_paper_size":"80mm","delivery_unit":"mm","delivery_printer_name":""}}}
        """;
        using var client = new ApiClient("http://127.0.0.1:3100", new FakeHttpMessageHandler(HttpStatusCode.OK, body));

        var result = await client.GetPrintSettingsAsync(1);

        Assert.Equal(1, result.StoreId);
        Assert.Equal("in", result.Tag.TagUnit);
        Assert.Equal(210m, result.Invoice.InvoiceWidthMm);
        Assert.Null(result.Delivery.DeliveryHeightMm);
    }

    [Fact]
    public async Task SavePrintSettingsAsync_SendsTagForm()
    {
        var body = """{"success":true,"data":{"saved":true}}""";
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, body);
        using var client = new ApiClient("http://127.0.0.1:3100", handler);

        var result = await client.SavePrintSettingsAsync(new SavePrintSettingsRequest { StoreId = 1, Form = "tag", TagUnit = "mm", TagWidth = 40, TagHeight = 80, TagPrinterName = "Zebra" });

        Assert.True(result.Saved);
        Assert.Contains("\"form\":\"tag\"", handler.LastRequestBody);
        Assert.Contains("\"tag_width\":40", handler.LastRequestBody);
    }
}
