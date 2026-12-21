using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Models.UserDataModels;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;
using IskolarsSaanTayo.Views.Auth;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class ProfileView : UserControl
{
    private readonly IUserProfileStorageService _profileStorage = new JsonUserProfileStorageService();
    private readonly JsonUserStorageService _userStorage = new();
    private UserProfile _userProfile = new();

    public ProfileView()
    {
        InitializeComponent();

        if (Session.GetRole() == Session.Role.User)
        {
            ShowSavedPlacesInternal();
            Dispatcher.BeginInvoke(new Action(LoadUserProfile));
        }
    }

    private void LoadUserProfile()
    {
        User? user = Session.GetUser();
        if (user == null) return;

        try
        {
            _userProfile = _profileStorage.Load(Session.GetPrincipalId()!);
        }
        catch (StorageReadException)
        {
            _userProfile = new UserProfile(string.Empty, string.Empty);
        }

        string displayName = _userProfile.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = user.Username;
        }

        WelcomeLabel.Text = $"Welcome back, {displayName}!";
        EmailLabel.Text = user.Email;
    }

    private void OpenEditProfile(object sender, RoutedEventArgs e)
    {
        EditProfileOverlay.Visibility = Visibility.Visible;

        string nickname = _userProfile.DisplayName;
        if (string.IsNullOrWhiteSpace(nickname))
        {
            nickname = Session.GetUser()?.Username ?? string.Empty;
        }

        EditProfileControl.GetNicknameField().Text = nickname;
        EditProfileControl.GetSaveButton().Click -= HandleSaveClick;
        EditProfileControl.GetSaveButton().Click += HandleSaveClick;
        EditProfileControl.GetBackButton().Click -= HandleBackClick;
        EditProfileControl.GetBackButton().Click += HandleBackClick;
    }

    private void HandleBackClick(object sender, RoutedEventArgs e)
    {
        CloseEditProfile();
    }

    private void HandleSaveClick(object sender, RoutedEventArgs e)
    {
        string newNickname = EditProfileControl.GetNicknameField().Text;
        _userProfile.DisplayName = newNickname;

        try
        {
            _profileStorage.Save(Session.GetPrincipalId()!, _userProfile);
        }
        catch (StorageWriteException)
        {
            return;
        }

        string current = EditProfileControl.GetCurrentPasswordField().Password;
        string newPass = EditProfileControl.GetNewPasswordField().Password;
        string confirm = EditProfileControl.GetConfirmPasswordField().Password;

        if (!string.IsNullOrWhiteSpace(current) || !string.IsNullOrWhiteSpace(newPass) || !string.IsNullOrWhiteSpace(confirm))
        {
            User? user = Session.GetUser();
            if (user == null) return;

            if (!string.Equals(user.Password, current, StringComparison.Ordinal))
            {
                ShowToast("Current password incorrect");
                return;
            }

            if (!string.Equals(newPass, confirm, StringComparison.Ordinal))
            {
                ShowToast("Passwords do not match");
                return;
            }

            try
            {
                _userStorage.UpdatePassword(Session.GetPrincipalId()!, newPass);
            }
            catch
            {
                return;
            }

            ShowToast("Password changed. Please log in again.");
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                ForceLogout();
            };
            timer.Start();
            return;
        }

        EditProfileControl.ClearFields();
        CloseEditProfile();
        LoadUserProfile();
        ShowToast("Saved successfully");
    }

    private void CloseEditProfile()
    {
        EditProfileOverlay.Visibility = Visibility.Collapsed;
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

    private static void ForceLogout()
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
