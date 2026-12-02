using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaAccountFormWindow : Window
{
    private readonly ApiClient _api;
    private readonly WaAccount? _existing;

    public WaAccountFormWindow(ApiClient api, List<StoreOption> stores) : this(api, stores, null)
    {
    }

    public WaAccountFormWindow(ApiClient api, List<StoreOption> stores, WaAccount? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;
        StoreBox.ItemsSource = stores;

        if (existing is not null)
        {
            Title = "Edit WhatsApp Account";
            HeaderText.Text = "Edit WhatsApp Account";
            SaveButton.Content = "Save Changes";
            AccessTokenLabel.Content = "Access Token (leave blank to keep current)";
            AppSecretLabel.Content = "App Secret (leave blank to keep current)";

            AccountNameBox.Text = existing.AccountName;
            StoreBox.SelectedItem = existing.StoreId is int sid ? stores.FirstOrDefault(s => s.Id == sid) : null;
            WabaIdBox.Text = existing.WabaId;
            PhoneNumberIdBox.Text = existing.PhoneNumberId;
            SenderDisplayNumberBox.Text = existing.SenderDisplayNumber ?? "";
            ApiVersionBox.Text = existing.ApiVersion;
            AppIdBox.Text = existing.AppId ?? "";
            WebhookVerifyTokenBox.Text = existing.WebhookVerifyToken ?? "";
            ActiveBox.IsChecked = existing.IsActive;
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var request = new SaveWaAccountRequest
        {
            Id = _existing?.Id,
            AccountName = AccountNameBox.Text.Trim(),
            StoreId = (StoreBox.SelectedItem as StoreOption)?.Id,
            WabaId = WabaIdBox.Text.Trim(),
            PhoneNumberId = PhoneNumberIdBox.Text.Trim(),
            SenderDisplayNumber = SenderDisplayNumberBox.Text.Trim(),
            ApiVersion = ApiVersionBox.Text.Trim(),
            AppId = AppIdBox.Text.Trim(),
            WebhookVerifyToken = WebhookVerifyTokenBox.Text.Trim(),
            IsActive = ActiveBox.IsChecked == true,
            AccessToken = AccessTokenBox.Password,
            AppSecret = AppSecretBox.Password,
        };

        SaveButton.IsEnabled = false;
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.SaveWaAccountAsync(request);
            DialogResult = true;
            Close();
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

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
