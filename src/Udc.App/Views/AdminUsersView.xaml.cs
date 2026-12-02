using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class AdminUsersView : UserControl
{
    private readonly ApiClient _api;

    public AdminUsersView(ApiClient api)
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
            var result = await _api.GetAdminUsersAsync();
            UsersGrid.ItemsSource = result.Users;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = $"Could not load users: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }

    private void NewUserButton_Click(object sender, RoutedEventArgs e)
    {
        var form = new AdminUserFormWindow(_api) { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() == true) _ = LoadAsync();
    }

    private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (UsersGrid.SelectedItem is AdminUser selected) EditUser(selected);
    }

    private void EditUser(AdminUser user)
    {
        var form = new AdminUserFormWindow(_api, user.Id) { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() == true) _ = LoadAsync();
    }

    private async void ToggleActiveButton_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is not AdminUser user) return;
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await _api.ToggleUserActiveAsync(user.Id);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ErrorText.Text = $"Could not change this user's active state: {ex.Message}";
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }
}
