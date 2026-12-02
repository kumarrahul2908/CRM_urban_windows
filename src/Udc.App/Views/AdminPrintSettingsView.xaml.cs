using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class AdminPrintSettingsView : UserControl
{
    private readonly ApiClient _api;
    private bool _loading;

    public AdminPrintSettingsView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync(null);
    }

    private static string ComboText(ComboBox box) => (box.SelectedItem as ComboBoxItem)?.Content as string ?? "";

    private static void SetComboText(ComboBox box, string value)
    {
        foreach (var item in box.Items)
            if (item is ComboBoxItem { Content: string content } && string.Equals(content, value, StringComparison.OrdinalIgnoreCase)) { box.SelectedItem = item; return; }
    }

    private static decimal? ParseOrNull(string text) => decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : null;

    private async Task LoadAsync(int? storeId)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            var result = await _api.GetPrintSettingsAsync(storeId);
            _loading = true;
            if (StoreBox.ItemsSource is null)
            {
                StoreBox.ItemsSource = result.Stores;
                StoreBox.SelectedItem = result.Stores.FirstOrDefault(s => s.Id == result.StoreId);
            }

            TagWidthBox.Text = result.Tag.TagWidthMm.ToString(CultureInfo.InvariantCulture);
            TagHeightBox.Text = result.Tag.TagHeightMm.ToString(CultureInfo.InvariantCulture);
            TagPrinterNameBox.Text = result.Tag.TagPrinterName;

            SetComboText(InvoicePrinterTypeBox, result.Invoice.InvoicePrinterType);
            InvoicePaperSizeBox.Text = result.Invoice.InvoicePaperSize;
            InvoiceWidthBox.Text = result.Invoice.InvoiceWidthMm.ToString(CultureInfo.InvariantCulture);
            InvoiceHeightBox.Text = result.Invoice.InvoiceHeightMm?.ToString(CultureInfo.InvariantCulture) ?? "";
            InvoicePrinterNameBox.Text = result.Invoice.InvoicePrinterName;

            SetComboText(DeliveryPrinterTypeBox, result.Delivery.DeliveryPrinterType);
            DeliveryPaperSizeBox.Text = result.Delivery.DeliveryPaperSize;
            DeliveryWidthBox.Text = result.Delivery.DeliveryWidthMm.ToString(CultureInfo.InvariantCulture);
            DeliveryHeightBox.Text = result.Delivery.DeliveryHeightMm?.ToString(CultureInfo.InvariantCulture) ?? "";
            DeliveryPrinterNameBox.Text = result.Delivery.DeliveryPrinterName;
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load print settings: {ex.Message}");
        }
        finally
        {
            _loading = false;
        }
    }

    private int? SelectedStoreId => (StoreBox.SelectedItem as StoreOption)?.Id;

    private async void StoreBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || SelectedStoreId is not int id) return;
        await LoadAsync(id);
    }

    private async void SaveTagButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedStoreId is not int storeId) { ShowError("Select a store."); return; }
        await SaveAsync(new SavePrintSettingsRequest
        {
            StoreId = storeId, Form = "tag", TagUnit = "mm",
            TagWidth = ParseOrNull(TagWidthBox.Text), TagHeight = ParseOrNull(TagHeightBox.Text), TagPrinterName = TagPrinterNameBox.Text.Trim(),
        });
    }

    private async void SaveInvoiceButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedStoreId is not int storeId) { ShowError("Select a store."); return; }
        await SaveAsync(new SavePrintSettingsRequest
        {
            StoreId = storeId, Form = "invoice", InvoiceUnit = "mm",
            InvoicePrinterType = ComboText(InvoicePrinterTypeBox), InvoicePaperSize = InvoicePaperSizeBox.Text.Trim(),
            InvoiceWidth = ParseOrNull(InvoiceWidthBox.Text), InvoiceHeight = ParseOrNull(InvoiceHeightBox.Text), InvoicePrinterName = InvoicePrinterNameBox.Text.Trim(),
        });
    }

    private async void SaveDeliveryButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedStoreId is not int storeId) { ShowError("Select a store."); return; }
        await SaveAsync(new SavePrintSettingsRequest
        {
            StoreId = storeId, Form = "delivery", DeliveryUnit = "mm",
            DeliveryPrinterType = ComboText(DeliveryPrinterTypeBox), DeliveryPaperSize = DeliveryPaperSizeBox.Text.Trim(),
            DeliveryWidth = ParseOrNull(DeliveryWidthBox.Text), DeliveryHeight = ParseOrNull(DeliveryHeightBox.Text), DeliveryPrinterName = DeliveryPrinterNameBox.Text.Trim(),
        });
    }

    private async Task SaveAsync(SavePrintSettingsRequest request)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.SavePrintSettingsAsync(request);
            await LoadAsync(request.StoreId);
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }
}
