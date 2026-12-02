using System.Windows;
using System.Windows.Controls;
using Udc.Client;

namespace Udc.App.Views;

public partial class WhatsAppAdminView : UserControl
{
    private readonly ApiClient _api;

    public WhatsAppAdminView(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        ShowAccounts();
    }

    private void SelectTab(Button active)
    {
        foreach (var b in new[] { TabAccounts, TabTemplates, TabAnalytics, TabMarketing, TabRateList, TabCampaigns, TabInbox })
            b.Style = (Style)FindResource(b == active ? "PrimaryButton" : "SecondaryButton");
    }

    private void ShowAccounts()
    {
        SelectTab(TabAccounts);
        SubContentArea.Content = new WaAccountsView(_api);
    }

    private void ShowTemplates()
    {
        SelectTab(TabTemplates);
        SubContentArea.Content = new WaTemplatesView(_api);
    }

    private void ShowAnalytics()
    {
        SelectTab(TabAnalytics);
        SubContentArea.Content = new WaAnalyticsView(_api);
    }

    private void ShowMarketing()
    {
        SelectTab(TabMarketing);
        SubContentArea.Content = new WaMarketingView(_api);
    }

    private void ShowRateList()
    {
        SelectTab(TabRateList);
        SubContentArea.Content = new WaRateListView(_api);
    }

    private void ShowCampaigns()
    {
        SelectTab(TabCampaigns);
        SubContentArea.Content = new WaCampaignsView(_api);
    }

    private void ShowInbox()
    {
        SelectTab(TabInbox);
        SubContentArea.Content = new WaInboxView(_api);
    }

    private void TabAccounts_Click(object sender, RoutedEventArgs e) => ShowAccounts();
    private void TabTemplates_Click(object sender, RoutedEventArgs e) => ShowTemplates();
    private void TabAnalytics_Click(object sender, RoutedEventArgs e) => ShowAnalytics();
    private void TabMarketing_Click(object sender, RoutedEventArgs e) => ShowMarketing();
    private void TabRateList_Click(object sender, RoutedEventArgs e) => ShowRateList();
    private void TabCampaigns_Click(object sender, RoutedEventArgs e) => ShowCampaigns();
    private void TabInbox_Click(object sender, RoutedEventArgs e) => ShowInbox();
}
