using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Models.UserDataModels;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class SavedPlacesView : UserControl
{
    private readonly IUserProfileStorageService _profileStorage = new JsonUserProfileStorageService();
    private readonly IPlaceStorageService _placeStorage = new JsonPlaceStorageService();

    public SavedPlacesView()
    {
        InitializeComponent();

        if (!Session.IsLoggedIn())
        {
            ShowEmpty();
            return;
        }

        LoadSavedPlaces();
    }

    public void LoadSavedPlaces()
    {
        PlacesFlowPane.Children.Clear();

        if (!Session.IsLoggedIn())
        {
            ShowEmpty();
            return;
        }

        UserProfile userProfile;
        try
        {
            userProfile = _profileStorage.Load(Session.GetPrincipalId()!);
        }
        catch (StorageReadException)
        {
            ShowEmpty();
            return;
        }

        List<string> savedIds = userProfile.SavedPlaceIds;
        if (savedIds == null || savedIds.Count == 0)
        {
            ShowEmpty();
            return;
        }

        foreach (string placeId in savedIds)
        {
            Place? place;
            try
            {
                place = _placeStorage.LoadById(placeId);
            }
            catch (StorageReadException)
            {
                continue;
            }

            if (place == null) continue;

            var card = new PlaceDetailsView
            {
                Margin = new Thickness(10)
            };
            card.SetPlaceData(
                place.PlaceId,
                place.Name,
                place.Category,
                place.Description,
                place.PhotoUrl);

            PlacesFlowPane.Children.Add(card);
        }

        if (PlacesFlowPane.Children.Count == 0)
        {
            ShowEmpty();
        }
        else
        {
            EmptyStateBox.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowEmpty()
    {
        PlacesFlowPane.Children.Clear();
        EmptyStateBox.Visibility = Visibility.Visible;
    }
}
