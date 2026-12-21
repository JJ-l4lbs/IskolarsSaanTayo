using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class BrowseView : UserControl
{
    private List<Place> _allCachedPlaces = new();
    private readonly IPlaceStorageService _storageService = new JsonPlaceStorageService();
    private readonly Action _refreshCallback;

    public BrowseView()
    {
        InitializeComponent();
        _refreshCallback = () => Dispatcher.Invoke(RefreshData);

        RefreshData();
        PlaceDataNotifier.Instance.Subscribe(_refreshCallback);
        Unloaded += (_, _) => PlaceDataNotifier.Instance.Unsubscribe(_refreshCallback);
    }

    private void RefreshData()
    {
        try
        {
            _allCachedPlaces = _storageService.LoadAll();
            DisplayPlaces(_allCachedPlaces);
        }
        catch
        {
            // Ignore read errors during refresh
        }
    }

    private void DisplayPlaces(IEnumerable<Place> placesToShow)
    {
        PlaceCardsPane.Children.Clear();

        foreach (Place place in placesToShow)
        {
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

            card.SetCategories(BuildCategories(place));
            PlaceCardsPane.Children.Add(card);
        }
    }

    private static string[] BuildCategories(Place place)
    {
        var tags = new List<string>();

        if (!string.IsNullOrEmpty(place.Budget)) tags.Add(place.Budget);
        if (!string.IsNullOrEmpty(place.VenueType)) tags.Add(place.VenueType);
        if (place.HasWifi) tags.Add("Has WiFi");
        if (place.HasCharging) tags.Add("Has Charging Sockets");
        if (place.AcceptsCash) tags.Add("Cash");
        if (place.AcceptsOnlinePayment) tags.Add("Online Payment");

        return tags.ToArray();
    }

    private void ShowAll(object sender, RoutedEventArgs e) => DisplayPlaces(_allCachedPlaces);
    private void FilterChill(object sender, RoutedEventArgs e) => FilterByCategory("Chill & Fun");
    private void FilterStudy(object sender, RoutedEventArgs e) => FilterByCategory("Study Nook");
    private void FilterFood(object sender, RoutedEventArgs e) => FilterByCategory("Food Trip");

    private void FilterByCategory(string category)
    {
        var filtered = _allCachedPlaces.Where(p => p.Category == category).ToList();
        DisplayPlaces(filtered);
    }
}
