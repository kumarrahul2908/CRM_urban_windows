using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaCampaignsView : UserControl
{
    private readonly ApiClient _api;
    private string? _mediaFilePath;

    public WaCampaignsView(ApiClient api)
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
            var result = await _api.GetWaCampaignsAsync();
            SegmentBox.ItemsSource = result.Segments;
            TemplateBox.ItemsSource = result.Templates;
            StoreBox.ItemsSource = result.StoreOptions;
            CampaignsGrid.ItemsSource = result.Campaigns;
            if (result.TableMissing) ShowError("The whatsapp_campaigns table does not exist yet.");
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load campaigns: {ex.Message}");
        }
    }

    private void SegmentOrStoreBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => PreviewText.Text = "";

    private async void PreviewButton_Click(object sender, RoutedEventArgs e)
    {
        if (SegmentBox.SelectedItem is not WaSegment segment)
        {
            ShowError("Select a segment first.");
            return;
        }

        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            var storeId = (StoreBox.SelectedItem as StoreOption)?.Id;
            var result = await _api.PreviewWaCampaignAsync(segment.Key, storeId);
            PreviewText.Text = result.Recipients.Count == 0
                ? "No eligible (WhatsApp opt-in) recipients in this segment."
                : $"{result.Recipients.Count} recipient(s): " + string.Join(", ", result.Recipients.Take(5).Select(r => r.FullName)) + (result.Recipients.Count > 5 ? ", ..." : "");
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ChooseMediaButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Images and PDFs (*.jpg;*.jpeg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf" };
        if (dialog.ShowDialog() != true) return;
        _mediaFilePath = dialog.FileName;
        MediaFileText.Text = Path.GetFileName(dialog.FileName);
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        var name = CampaignNameBox.Text.Trim();
        if (name.Length == 0 || SegmentBox.SelectedItem is not WaSegment segment || TemplateBox.SelectedItem is not WaTemplateOption template)
        {
            ShowError("Provide a campaign name and select both a segment and a template.");
            return;
        }

        ErrorBanner.Visibility = Visibility.Collapsed;
        SuccessBanner.Visibility = Visibility.Collapsed;
        try
        {
            (string FileName, byte[] Bytes)? media = null;
            if (_mediaFilePath is not null)
                media = (Path.GetFileName(_mediaFilePath), await File.ReadAllBytesAsync(_mediaFilePath));

            var storeId = (StoreBox.SelectedItem as StoreOption)?.Id;
            var result = await _api.SendWaCampaignAsync(name, segment.Key, template.Id, storeId, media);
            SuccessText.Text = result.Message;
            SuccessBanner.Visibility = Visibility.Visible;

            CampaignNameBox.Text = "";
            _mediaFilePath = null;
            MediaFileText.Text = "";
            PreviewText.Text = "";
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
        catch (IOException ex)
        {
            ShowError($"Could not read the selected media file: {ex.Message}");
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }
}
