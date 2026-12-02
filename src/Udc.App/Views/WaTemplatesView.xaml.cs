using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaTemplatesView : UserControl
{
    private readonly ApiClient _api;

    public WaTemplatesView(ApiClient api)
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
            var result = await _api.GetWaTemplatesAsync();
            TemplatesGrid.ItemsSource = result.Templates;
            KnownVariablesText.Text = "Known variables: " + string.Join(", ", result.KnownVariables);
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load templates: {ex.Message}");
        }
    }

    private void NewTemplateButton_Click(object sender, RoutedEventArgs e)
    {
        var form = new WaTemplateFormWindow(_api) { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() == true) _ = LoadAsync();
    }

    private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (TemplatesGrid.SelectedItem is WaTemplate selected)
        {
            var form = new WaTemplateFormWindow(_api, selected) { Owner = Window.GetWindow(this) };
            if (form.ShowDialog() == true) _ = LoadAsync();
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is not WaTemplate template) return;
        if (MessageBox.Show($"Delete the template \"{template.TemplateKey}\"?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.DeleteWaTemplateAsync(template.Id);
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
