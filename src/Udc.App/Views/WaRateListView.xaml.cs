using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaRateListView : UserControl
{
    private readonly ApiClient _api;

    public WaRateListView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadPriceListsAsync();
    }

    private async Task LoadPriceListsAsync()
    {
        try
        {
            var result = await _api.GetRateListPriceListsAsync();
            PriceListBox.ItemsSource = result.PriceLists;
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load price lists: {ex.Message}");
        }
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e) => await SearchAsync();
    private async void CustomerSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await SearchAsync();
    }

    private async Task SearchAsync()
    {
        var q = CustomerSearchBox.Text.Trim();
        if (q.Length == 0) return;
        ErrorBanner.Visibility = Visibility.Collapsed;
        SuccessBanner.Visibility = Visibility.Collapsed;
        try
        {
            var result = await _api.GetCustomersAsync(q);
            CustomerBox.ItemsSource = result.Results;
            if (result.Results.Count > 0) CustomerBox.SelectedIndex = 0;
            else ShowError("No matching customers found.");
        }
        catch (ApiException ex)
        {
            ShowError($"Could not search customers: {ex.Message}");
        }
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        if (CustomerBox.SelectedItem is not CustomerSummary customer)
        {
            ShowError("Search for and select a customer first.");
            return;
        }
        if (PriceListBox.SelectedItem is not PriceListOption priceList)
        {
            ShowError("Select a price list.");
            return;
        }

        ErrorBanner.Visibility = Visibility.Collapsed;
        SuccessBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.SendRateListAsync(new SendRateListRequest { CustomerId = customer.Id, PriceListId = priceList.Id });
            SuccessBanner.Visibility = Visibility.Visible;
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
