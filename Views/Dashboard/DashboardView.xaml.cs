using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.UI;
using IskolarsSaanTayo.Views.Auth;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class DashboardView : UserControl
{
    private bool _adminPanelOpen;
    private Admin? _admin;

    public DashboardView()
    {
        InitializeComponent();

        if (Session.GetRole() == Session.Role.Admin)
        {
            _admin = Session.GetAdmin();
        }

        ApplyRoleUI();
        PopulateUserInfo();
        LoadView(new MapView());
    }

    private void ApplyRoleUI()
    {
        if (Session.GetRole() == Session.Role.User)
        {
            AdminPanelButton.Visibility = Visibility.Collapsed;
            AdminOverlay.Visibility = Visibility.Collapsed;
        }
        else if (Session.GetRole() == Session.Role.Admin)
        {
            AdminPanelButton.Visibility = Visibility.Visible;
        }
    }

    private void PopulateUserInfo()
    {
        if (!Session.IsLoggedIn())
        {
            UserInfoBox.Visibility = Visibility.Collapsed;
            return;
        }

        Session.Role? role = Session.GetRole();
        string username = role switch
        {
            Session.Role.Admin => Session.GetAdmin()?.Username ?? string.Empty,
            Session.Role.User => Session.GetUser()?.Username ?? string.Empty,
            _ => string.Empty
        };

        string roleDisplay = role?.ToString() ?? string.Empty;
        UserInfoLabel.Text = $"{roleDisplay}: {username}";
    }

    private void ToggleAdminPanel(object sender, RoutedEventArgs e)
    {
        if (!EnsureAdminAccess())
        {
            return;
        }

        if (!_adminPanelOpen)
        {
            OpenAdminPanel();
        }
        else
        {
            CloseAdminPanel();
        }
    }

    private void HandleLogout(object sender, RoutedEventArgs e)
    {
        Session.Clear();
        MainWindow.Instance?.SetAuthWindowSize();
        MainWindow.Instance?.NavigateTo(new AccountSelectView());
    }

    private void ShowMap(object sender, RoutedEventArgs e) => LoadView(new MapView());
    private void ShowBrowse(object sender, RoutedEventArgs e) => LoadView(new BrowseView());
    private void ShowRankings(object sender, RoutedEventArgs e) => LoadView(new RankingsView());

    private void ShowProfile(object sender, RoutedEventArgs e)
    {
        if (Session.GetRole() == Session.Role.Admin)
        {
            LoadView(new AdminProfileView());
        }
        else
        {
            LoadView(new ProfileView());
        }
    }

    private void LoadView(UserControl view)
    {
        if (view is IAdminAware adminAware && _admin != null)
        {
            adminAware.SetAdmin(_admin);
        }

        ContentPane.Content = view;
    }

    private void OpenAdminPanel()
    {
        if (!EnsureAdminAccess())
        {
            return;
        }

        AdminCard.Content = new AdminPanelView();
        AdminOverlay.Visibility = Visibility.Visible;
        AdminPanelButton.Content = "Close Admin Panel";
        _adminPanelOpen = true;
    }

    private void CloseAdminPanel()
    {
        AdminCard.Content = null;
        AdminOverlay.Visibility = Visibility.Collapsed;
        AdminPanelButton.Content = "Admin Panel";
        _adminPanelOpen = false;
    }

    private bool EnsureAdminAccess()
    {
        if (Session.GetRole() != Session.Role.Admin)
        {
            LoadView(new MapView());
            return false;
        }

        return true;
    }
}
