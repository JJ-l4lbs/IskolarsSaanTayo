using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Exceptions;
using IskolarsSaanTayo.Models;
using IskolarsSaanTayo.Services;
using IskolarsSaanTayo.Storage;
using IskolarsSaanTayo.Storage.Impl;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class AdminPanelView : UserControl
{
    private readonly IPlaceStorageService _placeStorage = new JsonPlaceStorageService();

    public AdminPanelView()
    {
        InitializeComponent();
        ShowPlaceList();
    }

    private void ShowPlaceList()
    {
        ContentContainer.Children.Clear();
        try
        {
            List<Place> places = _placeStorage.LoadAll();
            foreach (Place place in places)
            {
                AddPlaceCard(place);
            }
        }
        catch (StorageReadException)
        {
            // Ignore
        }
    }

    private void ShowAddPlaceForm(object sender, RoutedEventArgs e)
    {
        var form = new AdminPlaceFormView();
        form.SetOnCancel(ShowPlaceList);
        form.SetOnSubmit((name, category, budget, venueType, description,
            hasWifi, hasCharging, acceptsCash, acceptsOnlinePayment) =>
        {
            var newPlace = new Place(
                name, category, description,
                string.Empty,
                budget, venueType, hasWifi, hasCharging,
                acceptsCash, acceptsOnlinePayment);

            try
            {
                _placeStorage.Save(newPlace);

                string? imagePath = form.GetSelectedImageFilePath();
                if (!string.IsNullOrEmpty(imagePath))
                {
                    string savedPath = PlaceImageUtil.SaveImage(newPlace.PlaceId, imagePath);
                    newPlace.UpdateBasicInfo(
                        newPlace.Name,
                        newPlace.Category,
                        newPlace.Description,
                        Path.GetFileName(savedPath));
                    _placeStorage.Update(newPlace);
                }

                PlaceDataNotifier.Instance.NotifyListeners();
                ShowPlaceList();
            }
            catch
            {
                // Ignore
            }
        });

        ContentContainer.Children.Clear();
        ContentContainer.Children.Add(form);
    }

    private void AddPlaceCard(Place place)
    {
        var card = new AdminPlaceCardView();
        card.SetData(
            place,
            onDeleteCallback: () =>
            {
                try
                {
                    _placeStorage.Delete(place.PlaceId);
                    PlaceDataNotifier.Instance.NotifyListeners();
                    ShowPlaceList();
                }
                catch (StorageWriteException)
                {
                    // Ignore
                }
            },
            onEditCallback: () => ShowEditPlaceForm(place));

        ContentContainer.Children.Add(card);
    }

    private void ShowEditPlaceForm(Place place)
    {
        var form = new AdminPlaceFormView();
        form.SetEditData(
            place.Name, place.Category, place.Budget,
            place.VenueType, place.Description, place.PhotoUrl);

        form.SetOnCancel(ShowPlaceList);
        form.SetOnSubmit((name, category, budget, venueType, description,
            hasWifi, hasCharging, acceptsCash, acceptsOnlinePayment) =>
        {
            place.UpdateBasicInfo(name, category, description, place.PhotoUrl);
            place.UpdateTags(budget, venueType, hasWifi, hasCharging, acceptsCash, acceptsOnlinePayment);

            try
            {
                string? newImagePath = form.GetSelectedImageFilePath();
                if (!string.IsNullOrEmpty(newImagePath))
                {
                    string savedPath = PlaceImageUtil.SaveImage(place.PlaceId, newImagePath);
                    place.UpdateBasicInfo(
                        place.Name,
                        place.Category,
                        place.Description,
                        Path.GetFileName(savedPath));
                }

                _placeStorage.Update(place);
                PlaceDataNotifier.Instance.NotifyListeners();
                ShowPlaceList();
            }
            catch
            {
                // Ignore
            }
        });

        ContentContainer.Children.Clear();
        ContentContainer.Children.Add(form);
    }
}
