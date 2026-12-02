using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class MainWindow : Window
{
    private enum CloseReason { UserQuit, LoggedOut, SettingsRequested }

    private readonly ApiClient _api;
    private CloseReason _closeReason = CloseReason.UserQuit;

    /// <summary>Fired when the user picks File &gt; Log out.</summary>
    public event Action? LoggedOut;

    /// <summary>Fired when the user picks File &gt; Settings...</summary>
    public event Action? SettingsRequested;

    /// <summary>Fired when this window closes for any other reason (Exit menu, Alt+F4, the X
    /// button) - the app should quit.</summary>
    public event Action? UserQuit;

    public MainWindow(ApiClient api, LoginResult login)
    {
        InitializeComponent();
        _api = api;
        Title = $"Urban Dry Clean CRM - {login.User.FullName} ({login.User.RoleName})";
        StatusBarText.Text = $"Signed in as {login.User.Username} - local server http://127.0.0.1:{App.CurrentConfig?.Port ?? 3100}";
        ShowDashboard();
        _ = RunStartupUpdateCheckAsync();

        Closed += (_, _) =>
        {
            switch (_closeReason)
            {
                case CloseReason.LoggedOut: LoggedOut?.Invoke(); break;
                case CloseReason.SettingsRequested: SettingsRequested?.Invoke(); break;
                default: UserQuit?.Invoke(); break;
            }
        };
    }

    private void SettingsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _closeReason = CloseReason.SettingsRequested;
        Close();
    }

    private void LogoutMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _ = _api.LogoutAsync(); // best-effort; the session is gone client-side either way
        TokenStore.Clear();
        _api.BearerToken = null;
        _closeReason = CloseReason.LoggedOut;
        Close();
    }

    private void OpenLogsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Paths.EnsureAppDataRoot();
            Process.Start(new ProcessStartInfo { FileName = Paths.LogDir, UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception) { /* nothing more we can do here */ }
    }

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e) => Close();

    private void RefreshMenuItem_Click(object sender, RoutedEventArgs e) => ShowDashboard();

    private void NavDashboard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowDashboard();
    private void NavCustomers_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowCustomers();
    private void NavOrders_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowOrders();
    private void NavWorkshop_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowWorkshop();
    private void NavBarcode_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowBarcode();
    private void NavReports_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowReports();
    private void NavWhatsApp_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowWhatsApp();
    private void NavAdmin_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => ShowAdmin();

    private void ShowDashboard()
    {
        SelectNav(NavDashboard);
        ContentArea.Content = new DashboardView(_api); // fresh instance each time - re-fetches on Loaded
    }

    private void ShowCustomers()
    {
        SelectNav(NavCustomers);
        ContentArea.Content = new CustomersView(_api);
    }

    private void ShowOrders()
    {
        SelectNav(NavOrders);
        ContentArea.Content = new OrdersView(_api);
    }

    private void ShowWorkshop()
    {
        SelectNav(NavWorkshop);
        ContentArea.Content = new WorkshopView(_api);
    }

    private void ShowBarcode()
    {
        SelectNav(NavBarcode);
        ContentArea.Content = new BarcodeLookupView(_api);
    }

    private void ShowReports()
    {
        SelectNav(NavReports);
        ContentArea.Content = new ReportsView(_api);
    }

    private void ShowWhatsApp()
    {
        SelectNav(NavWhatsApp);
        ContentArea.Content = new WhatsAppAdminView(_api);
    }

    private void ShowAdmin()
    {
        SelectNav(NavAdmin);
        ContentArea.Content = new AdminView(_api);
    }

    private void SelectNav(Border active)
    {
        foreach (var (border, text) in new[]
                 {
                     (NavDashboard, NavDashboardText), (NavCustomers, NavCustomersText), (NavOrders, NavOrdersText),
                     (NavWorkshop, NavWorkshopText), (NavBarcode, NavBarcodeText), (NavReports, NavReportsText),
                     (NavWhatsApp, NavWhatsAppText), (NavAdmin, NavAdminText),
                 })
        {
            var isActive = border == active;
            border.Background = isActive ? new SolidColorBrush(Color.FromRgb(0x12, 0x32, 0x5E)) : Brushes.Transparent;
            text.Foreground = isActive ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x5E, 0x6E, 0x93));
        }
    }

    private static Version CurrentVersion => System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 0);

    private static async Task<UpdateCheckResult> CheckForUpdatesAsync()
    {
        using var checker = new UpdateChecker();
        return await checker.CheckAsync(CurrentVersion);
    }

    /// <summary>Quiet check at startup: only ever adds a note to the status bar, and a failure (offline, rate
    /// limited, no releases yet) is swallowed - it must never get in the way of using the app.</summary>
    private async Task RunStartupUpdateCheckAsync()
    {
        try
        {
            var result = await CheckForUpdatesAsync();
            if (result.Status == UpdateStatus.UpdateAvailable)
                StatusBarText.Text += $" - Update {result.LatestVersion} available (Help > Check for updates)";
        }
        catch (Exception)
        {
            // intentionally ignored, see above
        }
    }

    private async void CheckUpdatesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        UpdateCheckResult result;
        try
        {
            result = await CheckForUpdatesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not check for updates: {ex.Message}", "Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        switch (result.Status)
        {
            case UpdateStatus.UpdateAvailable:
                var link = result.InstallerUrl ?? result.ReleaseUrl;
                if (link is null)
                {
                    MessageBox.Show(this, $"Version {result.LatestVersion} is available (you have {CurrentVersion}), but the release has no download link this app trusts. Ask whoever maintains the app for the new installer.",
                        "Update available", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;
                }
                var answer = MessageBox.Show(this,
                    $"Version {result.LatestVersion} is available (you have {CurrentVersion}).\n\nDownload the installer now? Close this app and run it to upgrade in place - your settings and data are kept.",
                    "Update available", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (answer == MessageBoxResult.Yes) OpenUrl(link);
                break;
            case UpdateStatus.UpToDate:
                MessageBox.Show(this, $"You're on the latest version ({CurrentVersion}).", "Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                break;
            case UpdateStatus.NoReleasesYet:
                MessageBox.Show(this, "No update has been published yet, so there is nothing newer to download.", "Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                break;
            default:
                MessageBox.Show(this, $"Could not check for updates: {result.ErrorMessage}", "Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
                break;
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception) { /* no browser / handler - nothing more we can do here */ }
    }

    private void AboutMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        MessageBox.Show(
            $"Urban Dry Clean CRM\nVersion {version}\n\nLocal server: http://127.0.0.1:{App.CurrentConfig?.Port ?? 3100}",
            "About", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
