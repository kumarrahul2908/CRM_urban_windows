using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class AdminSettingsView : UserControl
{
    private readonly ApiClient _api;
    private List<StorePrefixOption> _stores = new();

    public AdminSettingsView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync();
    }

    private static string BaseUrl => $"http://127.0.0.1:{App.CurrentConfig?.Port ?? 3100}";

    private async Task LoadAsync()
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        SuccessBanner.Visibility = Visibility.Collapsed;
        try
        {
            var result = await _api.GetAdminSettingsAsync();
            var s = result.Settings;
            BusinessNameBox.Text = s.BusinessName;
            GstinBox.Text = s.Gstin;
            AddressBox.Text = s.Address;
            PhoneBox.Text = s.Phone;
            WhatsappBox.Text = s.Whatsapp;
            EmailBox.Text = s.Email;
            OpeningTimeBox.Text = s.OpeningTime;
            ClosingTimeBox.Text = s.ClosingTime;
            InvoicePrefixBox.Text = s.InvoicePrefix;
            OrderPrefixBox.Text = s.OrderPrefix;
            BarcodePrefixBox.Text = s.BarcodePrefix;
            ShortOrderCodeEnabledBox.IsChecked = s.ShortOrderCodeEnabled;
            ShortOrderCodePrefixBox.Text = s.ShortOrderCodePrefix;
            ShortOrderCodeDigitsBox.Text = s.ShortOrderCodeDigits;
            CurrencySymbolBox.Text = s.CurrencySymbol;
            DeliveryChargeDefaultBox.Text = s.DeliveryChargeDefault;
            DefaultDueDaysBox.Text = s.DefaultDueDays;
            MaxCounterDiscountPercentBox.Text = s.MaxCounterDiscountPercent;
            AllowOverpaymentBox.IsChecked = s.AllowOverpayment;
            PasswordResetWaTemplateBox.Text = s.PasswordResetWaTemplate;
            PasswordResetWaLanguageBox.Text = s.PasswordResetWaLanguage;

            _stores = result.Stores;
            StoresGrid.ItemsSource = _stores;

            SetLogo(result.LogoUrl);
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load settings: {ex.Message}");
        }
    }

    private void SetLogo(string? logoUrl)
    {
        LogoImage.Source = string.IsNullOrEmpty(logoUrl) ? null : new BitmapImage(new Uri(BaseUrl + logoUrl));
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        StoresGrid.CommitEdit(DataGridEditingUnit.Row, true);

        var request = new SaveSettingsRequest
        {
            BusinessName = BusinessNameBox.Text.Trim(),
            Gstin = GstinBox.Text.Trim(),
            Address = AddressBox.Text.Trim(),
            Phone = PhoneBox.Text.Trim(),
            Whatsapp = WhatsappBox.Text.Trim(),
            Email = EmailBox.Text.Trim(),
            OpeningTime = OpeningTimeBox.Text.Trim(),
            ClosingTime = ClosingTimeBox.Text.Trim(),
            InvoicePrefix = InvoicePrefixBox.Text.Trim(),
            OrderPrefix = OrderPrefixBox.Text.Trim(),
            BarcodePrefix = BarcodePrefixBox.Text.Trim(),
            ShortOrderCodeEnabled = ShortOrderCodeEnabledBox.IsChecked == true,
            ShortOrderCodePrefix = ShortOrderCodePrefixBox.Text.Trim(),
            ShortOrderCodeDigits = ShortOrderCodeDigitsBox.Text.Trim(),
            CurrencySymbol = CurrencySymbolBox.Text.Trim(),
            DeliveryChargeDefault = DeliveryChargeDefaultBox.Text.Trim(),
            DefaultDueDays = DefaultDueDaysBox.Text.Trim(),
            MaxCounterDiscountPercent = MaxCounterDiscountPercentBox.Text.Trim(),
            AllowOverpayment = AllowOverpaymentBox.IsChecked == true,
            PasswordResetWaTemplate = PasswordResetWaTemplateBox.Text.Trim(),
            PasswordResetWaLanguage = PasswordResetWaLanguageBox.Text.Trim(),
            StorePrefixes = _stores.Select(s => new StorePrefixUpdate { StoreId = s.Id, CodePrefix = s.CodePrefix ?? "" }).ToList(),
        };

        SaveButton.IsEnabled = false;
        ErrorBanner.Visibility = Visibility.Collapsed;
        SuccessBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.SaveAdminSettingsAsync(request);
            SuccessBanner.Visibility = Visibility.Visible;
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    private async void UploadLogoButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog() != true) return;

        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            var bytes = await File.ReadAllBytesAsync(dialog.FileName);
            var result = await _api.UploadLogoAsync(Path.GetFileName(dialog.FileName), bytes);
            SetLogo(result.LogoUrl);
        }
        catch (ApiException ex)
        {
            ShowError($"Could not upload the logo: {ex.Message}");
        }
        catch (IOException ex)
        {
            ShowError($"Could not read the selected file: {ex.Message}");
        }
    }

    private async void DeleteLogoButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.DeleteLogoAsync();
            SetLogo(null);
        }
        catch (ApiException ex)
        {
            ShowError($"Could not delete the logo: {ex.Message}");
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }
}
