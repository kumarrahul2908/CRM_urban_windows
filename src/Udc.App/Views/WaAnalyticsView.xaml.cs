using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaAnalyticsView : UserControl
{
    private readonly ApiClient _api;

    public WaAnalyticsView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        var today = DateTime.Today;
        FromDatePicker.SelectedDate = new DateTime(today.Year, today.Month, 1);
        ToDatePicker.SelectedDate = today;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            var from = FromDatePicker.SelectedDate?.ToString("yyyy-MM-dd") ?? "";
            var to = ToDatePicker.SelectedDate?.ToString("yyyy-MM-dd") ?? "";
            var result = await _api.GetWaAnalyticsAsync(from, to);
            Render(result);
        }
        catch (ApiException ex)
        {
            ErrorText.Text = $"Could not load analytics: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }

    private void Render(WaAnalyticsResult r)
    {
        CountersPanel.Children.Clear();
        AddCard(CountersPanel, "Queued", r.Counters.Queued.ToString());
        AddCard(CountersPanel, "Sent", r.Counters.Sent.ToString());
        AddCard(CountersPanel, "Delivered", r.Counters.Delivered.ToString());
        AddCard(CountersPanel, "Read", r.Counters.Read.ToString());
        AddCard(CountersPanel, "Failed", r.Counters.Failed.ToString());
        if (r.QueueMissing) AddCard(CountersPanel, "Note", "outbound queue not set up yet");

        RatesPanel.Children.Clear();
        AddCard(RatesPanel, "Delivery Rate", $"{r.DeliveryRate:0.0}%", accent: true);
        AddCard(RatesPanel, "Read Rate", $"{r.ReadRate:0.0}%", accent: true);
        AddCard(RatesPanel, "Failure Rate", $"{r.FailureRate:0.0}%");

        CampaignStatsGrid.ItemsSource = r.CampaignStats;
    }

    private void AddCard(Panel panel, string label, string value, bool accent = false)
    {
        var card = new Border
        {
            Width = 170,
            Margin = new Thickness(0, 0, 10, 10),
            Padding = new Thickness(14, 12, 14, 12),
            CornerRadius = new CornerRadius(10),
            Background = Brushes.White,
            BorderBrush = (Brush)FindResource("BorderBrush"),
            BorderThickness = new Thickness(1),
        };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 0, 0, 6) });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 19, FontWeight = FontWeights.Bold, Foreground = accent ? (Brush)FindResource("PrimaryBrush") : (Brush)FindResource("TextBrush") });
        card.Child = stack;
        panel.Children.Add(card);
    }

    private async void LoadButton_Click(object sender, RoutedEventArgs e) => await LoadAsync();
}
