using System.Windows;
using System.Windows.Controls;
using Udc.Client;

namespace Udc.App.Views;

public partial class AdminView : UserControl
{
    private readonly ApiClient _api;

    public AdminView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        ShowUsers();
    }

    private void SelectTab(Button active)
    {
        foreach (var b in new[] { TabUsers, TabSettings, TabPrintSettings })
            b.Style = (Style)FindResource(b == active ? "PrimaryButton" : "SecondaryButton");
    }

    private void ShowUsers()
    {
        SelectTab(TabUsers);
        SubContentArea.Content = new AdminUsersView(_api);
    }

    private void ShowSettings()
    {
        SelectTab(TabSettings);
        SubContentArea.Content = new AdminSettingsView(_api);
    }

    private void ShowPrintSettings()
    {
        SelectTab(TabPrintSettings);
        SubContentArea.Content = new AdminPrintSettingsView(_api);
    }

    private void TabUsers_Click(object sender, RoutedEventArgs e) => ShowUsers();
    private void TabSettings_Click(object sender, RoutedEventArgs e) => ShowSettings();
    private void TabPrintSettings_Click(object sender, RoutedEventArgs e) => ShowPrintSettings();
}
