using System.Windows;
using System.Windows.Controls;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaMarketingView : UserControl
{
    private readonly ApiClient _api;

    public WaMarketingView(ApiClient api)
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
            var result = await _api.GetWaMarketingRulesAsync();
            SegmentBox.ItemsSource = result.Segments;
            TemplateBox.ItemsSource = result.Templates;
            StoreBox.ItemsSource = result.Stores;
            RulesGrid.ItemsSource = result.Rules;
            if (result.TableMissing) ShowError("The whatsapp_marketing_rules table does not exist yet.");
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load marketing rules: {ex.Message}");
        }
    }

    private async void CreateRuleButton_Click(object sender, RoutedEventArgs e)
    {
        var name = RuleNameBox.Text.Trim();
        if (name.Length == 0 || SegmentBox.SelectedItem is not WaSegment segment || TemplateBox.SelectedItem is not WaTemplateOption template)
        {
            ShowError("Provide a name and select both a segment and a template.");
            return;
        }

        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.SaveMarketingRuleAsync(new SaveMarketingRuleRequest
            {
                RuleName = name,
                SegmentKey = segment.Key,
                TemplateId = template.Id,
                StoreId = (StoreBox.SelectedItem as StoreOption)?.Id,
            });
            RuleNameBox.Text = "";
            SegmentBox.SelectedItem = null;
            TemplateBox.SelectedItem = null;
            StoreBox.SelectedItem = null;
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
    }

    private async void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is not WaMarketingRule rule) return;
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.ToggleMarketingRuleAsync(rule.Id);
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
