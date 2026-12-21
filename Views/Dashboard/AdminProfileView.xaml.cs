using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;
using IskolarsSaanTayo.UI;
using IskolarsSaanTayo.Views.Auth;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class AdminProfileView : UserControl, IAdminAware
{
    private readonly IAdminStorageService _adminStorage = new JsonAdminStorageService();
    private Admin? _admin;

    public AdminProfileView()
    {
        InitializeComponent();

        if (Session.GetRole() == Session.Role.Admin)
        {
            _admin = Session.GetAdmin();
            LoadAdminProfile();
        }

        ShowSavedPlacesInternal();
    }

    public void SetAdmin(Admin admin)
    {
        _admin = admin;
        LoadAdminProfile();
    }

    private void LoadAdminProfile()
    {
        if (_admin == null) return;

        WelcomeLabel.Text = $"Welcome back, {_admin.Username}!";
        EmailLabel.Text = _admin.Email;
    }

    private void OpenEditProfile(object sender, RoutedEventArgs e)
    {
        EditProfileOverlay.Visibility = Visibility.Visible;

        EditProfileControl.GetNicknameField().Text = "Admins cannot change username";
        EditProfileControl.GetNicknameField().IsEnabled = false;

        EditProfileControl.GetSaveButton().Click -= HandleSaveClick;
        EditProfileControl.GetSaveButton().Click += HandleSaveClick;
        EditProfileControl.GetBackButton().Click -= HandleBackClick;
        EditProfileControl.GetBackButton().Click += HandleBackClick;
    }

    private void HandleBackClick(object sender, RoutedEventArgs e) => CloseEditProfile();

    private void HandleSaveClick(object sender, RoutedEventArgs e)
    {
        if (_admin == null) return;

        string current = EditProfileControl.GetCurrentPasswordField().Password;
        string newPass = EditProfileControl.GetNewPasswordField().Password;
        string confirm = EditProfileControl.GetConfirmPasswordField().Password;

        if (string.IsNullOrWhiteSpace(current) && string.IsNullOrWhiteSpace(newPass) && string.IsNullOrWhiteSpace(confirm))
        {
            ShowToast("No changes made");
            return;
        }

        if (string.IsNullOrWhiteSpace(current) || string.IsNullOrWhiteSpace(newPass) || string.IsNullOrWhiteSpace(confirm))
        {
            ShowToast("All password fields are required");
            return;
        }

        if (!string.Equals(_admin.Password, current, StringComparison.Ordinal))
        {
            ShowToast("Current password incorrect");
            return;
        }

        if (!string.Equals(newPass, confirm, StringComparison.Ordinal))
        {
            ShowToast("New passwords do not match");
            return;
        }

        try
        {
            var updated = new AdminData(_admin.AdminId, _admin.Username, newPass, _admin.Email);
            _adminStorage.SaveAdmin(updated);
        }
        catch (StorageWriteException)
        {
            ShowToast("Failed to update password");
            return;
        }

        ShowToast("Password changed. Please log in again.");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            RedirectToLogin();
        };
        timer.Start();
    }

    private void CloseEditProfile()
    {
        EditProfileOverlay.Visibility = Visibility.Collapsed;
        EditProfileControl.ClearFields();
    }

    private void ShowToast(string message)
    {
        ToastText.Text = message;
        ToastBanner.Visibility = Visibility.Visible;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) =>
        {
            ToastBanner.Visibility = Visibility.Collapsed;
            timer.Stop();
        };
        timer.Start();
    }

    private static void RedirectToLogin()
    {
        Session.Clear();
        MainWindow.Instance?.SetAuthWindowSize();
        MainWindow.Instance?.NavigateTo(new AccountSelectView());
    }

    private void ShowSavedPlaces(object sender, RoutedEventArgs e) => ShowSavedPlacesInternal();
    private void ShowMyReviews(object sender, RoutedEventArgs e) => ShowMyReviewsInternal();

    private void ShowSavedPlacesInternal()
    {
        SavedPlacesPane.Visibility = Visibility.Visible;
        MyReviewsPane.Visibility = Visibility.Collapsed;
    }

    private void ShowMyReviewsInternal()
    {
        SavedPlacesPane.Visibility = Visibility.Collapsed;
        MyReviewsPane.Visibility = Visibility.Visible;
    }
}
