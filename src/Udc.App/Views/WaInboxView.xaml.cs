using System.Windows;
using System.Windows.Controls;
using Udc.Client;

namespace Udc.App.Views;

public partial class WaInboxView : UserControl
{
    private readonly ApiClient _api;

    public WaInboxView(ApiClient api)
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
            var result = await _api.GetWaInboxTemplatesAsync();
            TemplatesGrid.ItemsSource = result.Templates;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = $"Could not load templates: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }
}
