using System.Linq;
using System.Windows;
using Udc.Client;
using Udc.Client.Models;

namespace Udc.App.Views;

public partial class AdminUserFormWindow : Window
{
    private readonly ApiClient _api;
    private readonly int? _userId;

    public AdminUserFormWindow(ApiClient api) : this(api, null)
    {
    }

    public AdminUserFormWindow(ApiClient api, int? userId)
    {
        InitializeComponent();
        _api = api;
        _userId = userId;
        if (userId is int)
        {
            Title = "Edit User";
            HeaderText.Text = "Edit User";
            SaveButton.Content = "Save Changes";
            PasswordLabel.Content = "New password (leave blank to keep current)";
            ActiveBox.Visibility = Visibility.Visible;
        }
        Loaded += async (_, _) => await LoadLookupsAsync();
    }

    private async Task LoadLookupsAsync()
    {
        try
        {
            var result = await _api.GetAdminUsersAsync();
            RoleBox.ItemsSource = result.Roles;
            StoreBox.ItemsSource = result.Stores;
            WorkshopBox.ItemsSource = result.Workshops;

            if (_userId is int id)
            {
                var existing = result.Users.FirstOrDefault(u => u.Id == id);
                if (existing is null) { ShowError("This user could not be found."); return; }
                FullNameBox.Text = existing.FullName;
                UsernameBox.Text = existing.Username;
                EmployeeCodeBox.Text = existing.EmployeeCode ?? "";
                EmailBox.Text = existing.Email ?? "";
                MobileBox.Text = existing.Mobile ?? "";
                RoleBox.SelectedItem = result.Roles.FirstOrDefault(r => r.Id == existing.RoleId);
                StoreBox.SelectedItem = existing.StoreId is int sid ? result.Stores.FirstOrDefault(s => s.Id == sid) : null;
                WorkshopBox.SelectedItem = existing.WorkshopId is int wid ? result.Workshops.FirstOrDefault(w => w.Id == wid) : null;
                ActiveBox.IsChecked = existing.IsActive;
            }
            else if (result.Roles.Count > 0)
            {
                RoleBox.SelectedIndex = 0;
            }
        }
        catch (ApiException ex)
        {
            ShowError($"Could not load roles/stores/workshops: {ex.Message}");
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var fullName = FullNameBox.Text.Trim();
        var username = UsernameBox.Text.Trim();
        if (fullName.Length == 0 || username.Length == 0)
        {
            ShowError("Full name and username are required.");
            return;
        }
        if (RoleBox.SelectedItem is not RoleOption role)
        {
            ShowError("Please select a role.");
            return;
        }

        var request = new SaveUserRequest
        {
            UserId = _userId,
            FullName = fullName,
            Username = username,
            Email = EmailBox.Text.Trim(),
            Mobile = MobileBox.Text.Trim(),
            EmployeeCode = EmployeeCodeBox.Text.Trim(),
            RoleId = role.Id,
            StoreId = (StoreBox.SelectedItem as StoreOption)?.Id,
            WorkshopId = (WorkshopBox.SelectedItem as AdminWorkshopOption)?.Id,
            IsActive = _userId is null || ActiveBox.IsChecked == true,
            Password = PasswordBox.Password,
        };

        SaveButton.IsEnabled = false;
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            if (_userId is int)
                await _api.UpdateUserAsync(request);
            else
                await _api.CreateUserAsync(request);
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
