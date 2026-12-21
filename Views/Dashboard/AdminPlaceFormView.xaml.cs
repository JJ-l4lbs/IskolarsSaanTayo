using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class AdminPlaceFormView : UserControl
{
    public delegate void PlaceSubmitHandler(
        string name,
        string category,
        string budget,
        string venueType,
        string description,
        bool hasWifi,
        bool hasCharging,
        bool acceptsCash,
        bool acceptsOnlinePayment);

    private string? _selectedImageFilePath;
    private Action? _onCancel;
    private PlaceSubmitHandler? _onSubmit;

    public AdminPlaceFormView()
    {
        InitializeComponent();

        CategoryComboBox.Items.Add("Chill & Fun");
        CategoryComboBox.Items.Add("Study Nook");
        CategoryComboBox.Items.Add("Food Trip");

        BudgetComboBox.Items.Add("Petsa de Peligro (₱1–100)");
        BudgetComboBox.Items.Add("Sakto Lang (₱100–150)");
        BudgetComboBox.Items.Add("Treat Yourself (₱150+)");

        VenueTypeComboBox.Items.Add("Air-Conditioned");
        VenueTypeComboBox.Items.Add("Open Air");

        PhotoPreview.Source = null;
    }

    public void SetOnCancel(Action onCancel) => _onCancel = onCancel;
    public void SetOnSubmit(PlaceSubmitHandler onSubmit) => _onSubmit = onSubmit;
    public string? GetSelectedImageFilePath() => _selectedImageFilePath;

    private void ChooseImage(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Place Image",
            Filter = "Image Files|*.png;*.jpg;*.jpeg"
        };

        if (dialog.ShowDialog() == true)
        {
            _selectedImageFilePath = dialog.FileName;
            PhotoUrlField.Text = Path.GetFileName(_selectedImageFilePath);

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(_selectedImageFilePath, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            PhotoPreview.Source = bitmap;
        }
    }

    public void SetEditData(
        string name,
        string category,
        string budget,
        string venueType,
        string description,
        string? photoUrl)
    {
        PlaceNameField.Text = name;
        CategoryComboBox.SelectedItem = category;
        BudgetComboBox.SelectedItem = budget;
        VenueTypeComboBox.SelectedItem = venueType;
        DescriptionField.Text = description;
        PhotoUrlField.Text = photoUrl ?? string.Empty;
        PhotoPreview.Source = null;
        _selectedImageFilePath = null;
    }

    private void Submit(object sender, RoutedEventArgs e)
    {
        string name = PlaceNameField.Text.Trim();
        string? category = CategoryComboBox.SelectedItem as string;
        string? budget = BudgetComboBox.SelectedItem as string;
        string? venueType = VenueTypeComboBox.SelectedItem as string;
        string description = DescriptionField.Text.Trim();

        if (string.IsNullOrEmpty(name)
            || category == null
            || budget == null
            || venueType == null
            || string.IsNullOrEmpty(description))
        {
            MessageBox.Show("All required fields must be filled.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _onSubmit?.Invoke(
            name,
            category,
            budget,
            venueType,
            description,
            WifiCheckBox.IsChecked == true,
            ChargingCheckBox.IsChecked == true,
            CashCheckBox.IsChecked == true,
            OnlinePaymentCheckBox.IsChecked == true);
    }

    private void Cancel(object sender, RoutedEventArgs e) => _onCancel?.Invoke();
}
