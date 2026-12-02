using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaAccountsView : UserControl
{
    private readonly ApiClient _api;
    private List<StoreOption> _stores = new();

    public WaAccountsView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            var result = await _api.GetWaAccountsAsync();
            AccountsGrid.ItemsSource = result.Accounts;
            _stores = result.Stores;
            if (result.TableMissing) ShowError("The whatsapp_accounts table does not exist yet.");
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load WhatsApp accounts: {ex.Message}");
        }
    }

    private void NewAccountButton_Click(object sender, RoutedEventArgs e)
    {
        var form = new WaAccountFormWindow(_api, _stores) { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() == true) _ = LoadAsync();
    }

    private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (AccountsGrid.SelectedItem is WaAccount selected)
        {
            var form = new WaAccountFormWindow(_api, _stores, selected) { Owner = Window.GetWindow(this) };
            if (form.ShowDialog() == true) _ = LoadAsync();
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is not WaAccount account) return;
        if (MessageBox.Show($"Delete the WhatsApp account \"{account.AccountName}\"?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.DeleteWaAccountAsync(account.Id);
            await LoadAsync();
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
