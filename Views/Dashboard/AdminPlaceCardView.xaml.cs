using System;
using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Models;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class AdminPlaceCardView : UserControl
{
    private Action? _onDeleteCallback;
    private Action? _onEditCallback;

    public AdminPlaceCardView()
    {
        InitializeComponent();
    }

    public void SetData(Place place, Action onDeleteCallback, Action onEditCallback)
    {
        PlaceNameLabel.Text = place.Name;
        CategoryLabel.Text = place.Category;
        DescriptionLabel.Text = place.Description;

        _onDeleteCallback = onDeleteCallback;
        _onEditCallback = onEditCallback;
    }

    private void EditPlace(object sender, RoutedEventArgs e) => _onEditCallback?.Invoke();
    private void DeletePlace(object sender, RoutedEventArgs e) => _onDeleteCallback?.Invoke();
}
