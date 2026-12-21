using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Models.UserDataModels;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class PlaceDetailsView : UserControl
{
    private int _selectedRating;
    private string? _placeId;

    private readonly PlaceRatingService _ratingService = PlaceRatingService.Instance;
    private readonly IUserProfileStorageService _profileStorage = new JsonUserProfileStorageService();

    public PlaceDetailsView()
    {
        InitializeComponent();
        InitSaveButton();
    }

    private void LoadPlaceImage(string? photoFileName)
    {
        PlaceImageView.Source = null;
        NoPhotoLabel.Visibility = Visibility.Visible;

        if (string.IsNullOrWhiteSpace(photoFileName))
        {
            return;
        }

        string imagePath = Path.Combine(AppContext.BaseDirectory, "data", "place-images", photoFileName);
        if (!File.Exists(imagePath))
        {
            return;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();

            PlaceImageView.Source = bitmap;
            NoPhotoLabel.Visibility = Visibility.Collapsed;
        }
        catch
        {
            PlaceImageView.Source = null;
            NoPhotoLabel.Visibility = Visibility.Visible;
        }
    }

    private void InitSaveButton()
    {
        if (!Session.IsLoggedIn())
        {
            SavePlaceButton.Visibility = Visibility.Collapsed;
        }
    }

    private void OnSavePlaceClick(object sender, RoutedEventArgs e)
    {
        if (_placeId == null || !Session.IsLoggedIn())
        {
            return;
        }

        string principalId = Session.GetPrincipalId()!;
        UserProfile profile;
        try
        {
            profile = _profileStorage.Load(principalId);
        }
        catch (StorageReadException)
        {
            profile = new UserProfile();
        }

        if (profile.HasSavedPlace(_placeId))
        {
            profile.RemoveSavedPlace(_placeId);
        }
        else
        {
            profile.SavePlace(_placeId);
        }

        try
        {
            _profileStorage.Save(principalId, profile);
        }
        catch (StorageWriteException)
        {
            // Ignore
        }

        SyncSaveState();
    }

    private void SyncSaveState()
    {
        if (!Session.IsLoggedIn() || _placeId == null)
        {
            SavePlaceButton.IsChecked = false;
            SavePlaceButton.Content = "☆";
            return;
        }

        try
        {
            UserProfile profile = _profileStorage.Load(Session.GetPrincipalId()!);
            bool saved = profile.HasSavedPlace(_placeId);
            SavePlaceButton.IsChecked = saved;
            SavePlaceButton.Content = saved ? "★" : "☆";
        }
        catch (StorageReadException)
        {
            SavePlaceButton.IsChecked = false;
            SavePlaceButton.Content = "☆";
        }
    }

    public void SetCategories(params string[] categories)
    {
        CategoryFlowPane.Children.Clear();
        foreach (string c in categories)
        {
            CategoryFlowPane.Children.Add(CreateCategoryPill(c));
        }
    }

    private static Border CreateCategoryPill(string text)
    {
        string bg = "#F3F4F6";
        string fg = "#374151";
        string bd = "#D1D5DB";
        FontWeight fw = FontWeights.Normal;

        if (text == "Study Nook") { bg = "#00C853"; fg = "#FFFFFF"; bd = bg; fw = FontWeights.Bold; }
        else if (text == "Chill & Fun") { bg = "#FBC02D"; fg = "#FFFFFF"; bd = bg; fw = FontWeights.Bold; }
        else if (text == "Food Trip") { bg = "#FF6D00"; fg = "#FFFFFF"; bd = bg; fw = FontWeights.Bold; }
        else if (text.Contains("WiFi") || text.Contains("Charging")) { bg = "#E3F2FD"; fg = "#1E40AF"; bd = "#93C5FD"; fw = FontWeights.Bold; }

        return new Border
        {
            Background = (Brush)new BrushConverter().ConvertFromString(bg)!,
            BorderBrush = (Brush)new BrushConverter().ConvertFromString(bd)!,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 4, 12, 4),
            Margin = new Thickness(0, 0, 8, 8),
            Child = new TextBlock
            {
                Text = text,
                Foreground = (Brush)new BrushConverter().ConvertFromString(fg)!,
                FontSize = 12,
                FontWeight = fw
            }
        };
    }

    private void RefreshRatingsUI()
    {
        if (_placeId == null) return;

        int count = _ratingService.GetReviewCount(_placeId);
        double avg = _ratingService.GetAverageRating(_placeId);

        ReviewsContainer.Children.Clear();

        if (count == 0)
        {
            NoRatingsLabel.Visibility = Visibility.Visible;
            RatingBar.Visibility = Visibility.Collapsed;
            return;
        }

        NoRatingsLabel.Visibility = Visibility.Collapsed;
        RatingBar.Visibility = Visibility.Visible;
        AverageRatingLabel.Text = $"{avg:F1}";
        ReviewCountLabel.Text = $"({count} reviews)";

        string? principalId = Session.GetPrincipalId();
        if (principalId != null)
        {
            PlaceRating? userRating = _ratingService.GetUserRating(_placeId, principalId);
            if (userRating != null)
            {
                ReviewsContainer.Children.Add(CreateReviewCard(userRating));
            }
        }
    }

    private static Border CreateReviewCard(PlaceRating r)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = new string('★', r.Stars) + new string('☆', 5 - r.Stars),
            Foreground = (Brush)new BrushConverter().ConvertFromString("#FBC02D")!,
            Margin = new Thickness(0, 0, 0, 4)
        });
        stack.Children.Add(new TextBlock
        {
            Text = r.Comment,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 4)
        });
        stack.Children.Add(new TextBlock
        {
            Text = $"Your Review • {r.Timestamp:yyyy-MM-dd}",
            FontSize = 10,
            Foreground = (Brush)new BrushConverter().ConvertFromString("#999999")!
        });

        return new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(8),
            BorderBrush = (Brush)new BrushConverter().ConvertFromString("#EEEEEE")!,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = stack
        };
    }

    private void OnStarClick(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton btn && int.TryParse(btn.Tag?.ToString(), out int value))
        {
            _selectedRating = value;
            ToggleButton[] stars = { Star1, Star2, Star3, Star4, Star5 };
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].IsChecked = i < value;
            }
        }
    }

    private void OnLeaveRatingClick(object sender, RoutedEventArgs e) => ShowRatingForm();

    private void OnEditRatingClick(object sender, RoutedEventArgs e)
    {
        LoadExistingUserRating();
        ShowRatingForm();
    }

    private void OnDeleteRatingClick(object sender, RoutedEventArgs e)
    {
        if (_placeId == null || Session.GetPrincipalId() == null) return;
        _ratingService.RemoveRating(_placeId, Session.GetPrincipalId()!);
        ClearRatingForm();
        RefreshRatingsUI();
        SyncUserRatingState();
    }

    private void SubmitRating(object sender, RoutedEventArgs e)
    {
        if (_selectedRating == 0)
        {
            MessageBox.Show("Please select a rating.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_placeId == null || Session.GetPrincipalId() == null) return;

        _ratingService.AddOrUpdateRating(_placeId, Session.GetPrincipalId()!, _selectedRating, FeedbackTextArea.Text);
        ClearRatingForm();
        RefreshRatingsUI();
        SyncUserRatingState();
    }

    private void CancelRating(object sender, RoutedEventArgs e)
    {
        ClearRatingForm();
        SyncUserRatingState();
    }

    private void LoadExistingUserRating()
    {
        if (_placeId == null || Session.GetPrincipalId() == null) return;

        PlaceRating? rating = _ratingService.GetUserRating(_placeId, Session.GetPrincipalId()!);
        if (rating == null) return;

        _selectedRating = rating.Stars;
        FeedbackTextArea.Text = rating.Comment;
        ToggleButton[] stars = { Star1, Star2, Star3, Star4, Star5 };
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].IsChecked = i < _selectedRating;
        }
    }

    private void ClearRatingForm()
    {
        _selectedRating = 0;
        FeedbackTextArea.Text = string.Empty;
        Star1.IsChecked = false;
        Star2.IsChecked = false;
        Star3.IsChecked = false;
        Star4.IsChecked = false;
        Star5.IsChecked = false;
    }

    private void SyncUserRatingState()
    {
        if (Session.GetUser() == null || _placeId == null)
        {
            ShowNoRatingsState();
            LeaveRatingButton.Visibility = Visibility.Collapsed;
            return;
        }

        if (_ratingService.HasUserRated(_placeId, Session.GetPrincipalId()!))
        {
            ShowAlreadyRatedState();
        }
        else
        {
            ShowNoRatingsState();
        }
    }

    private void ShowRatingForm()
    {
        RatingFormContainer.Visibility = Visibility.Visible;
        LeaveRatingButton.Visibility = Visibility.Collapsed;
        AlreadyRatedBox.Visibility = Visibility.Collapsed;
        ReviewsContainer.Visibility = Visibility.Collapsed;
    }

    private void ShowAlreadyRatedState()
    {
        AlreadyRatedBox.Visibility = Visibility.Visible;
        RatingFormContainer.Visibility = Visibility.Collapsed;
        LeaveRatingButton.Visibility = Visibility.Collapsed;
        ReviewsContainer.Visibility = Visibility.Visible;
    }

    private void ShowNoRatingsState()
    {
        AlreadyRatedBox.Visibility = Visibility.Collapsed;
        RatingFormContainer.Visibility = Visibility.Collapsed;
        LeaveRatingButton.Visibility = Visibility.Visible;
        ReviewsContainer.Visibility = Visibility.Visible;
    }

    public void SetPlaceData(string placeId, string name, string type, string description, string? photoUrl)
    {
        _placeId = placeId;
        PlaceNameLabel.Text = name;
        PlaceTypeLabel.Text = type;

        string bg = "#DFF5E1";
        string fg = "#374151";
        if (type == "Study Nook") { bg = "#00C853"; fg = "#FFFFFF"; }
        else if (type == "Chill & Fun") { bg = "#FBC02D"; fg = "#FFFFFF"; }
        else if (type == "Food Trip") { bg = "#FF6D00"; fg = "#FFFFFF"; }

        PlaceTypeBadge.Background = (Brush)new BrushConverter().ConvertFromString(bg)!;
        PlaceTypeLabel.Foreground = (Brush)new BrushConverter().ConvertFromString(fg)!;

        PlaceDescriptionLabel.Text = description;

        LoadPlaceImage(photoUrl);
        RefreshRatingsUI();
        SyncUserRatingState();
        SyncSaveState();
    }
}
