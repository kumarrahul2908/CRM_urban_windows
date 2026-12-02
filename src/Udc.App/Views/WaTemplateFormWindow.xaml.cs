using System.Windows;
using System.Windows.Controls;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class WaTemplateFormWindow : Window
{
    private readonly ApiClient _api;
    private readonly WaTemplate? _existing;

    public WaTemplateFormWindow(ApiClient api) : this(api, null)
    {
    }

    public WaTemplateFormWindow(ApiClient api, WaTemplate? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        if (existing is not null)
        {
            Title = "Edit Template";
            HeaderText.Text = "Edit Template";
            SaveButton.Content = "Save Changes";
            TemplateKeyBox.Text = existing.TemplateKey;
            SetComboText(ChannelBox, existing.Channel);
            SubjectBox.Text = existing.Subject ?? "";
            BodyBox.Text = existing.Body;
            ActiveBox.IsChecked = existing.IsActive;
        }
    }

    private static string ComboText(ComboBox box) => (box.SelectedItem as ComboBoxItem)?.Content as string ?? "";

    private static void SetComboText(ComboBox box, string value)
    {
        foreach (var item in box.Items)
            if (item is ComboBoxItem { Content: string content } && string.Equals(content, value, StringComparison.OrdinalIgnoreCase)) { box.SelectedItem = item; return; }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var templateKey = TemplateKeyBox.Text.Trim();
        var body = BodyBox.Text.Trim();
        if (templateKey.Length == 0 || body.Length == 0)
        {
            ShowError("Template key and message body are required.");
            return;
        }

        var request = new SaveWaTemplateRequest
        {
            Id = _existing?.Id,
            TemplateKey = templateKey,
            Channel = ComboText(ChannelBox),
            Subject = SubjectBox.Text.Trim(),
            Body = body,
            IsActive = ActiveBox.IsChecked == true,
        };

        SaveButton.IsEnabled = false;
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.SaveWaTemplateAsync(request);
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
