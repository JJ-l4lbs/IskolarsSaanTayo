using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace IskolarsSaanTayo.Views.Dashboard;

public partial class MapView : UserControl
{
    public MapView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await MapWebView.EnsureCoreWebView2Async();
            string htmlPath = Path.Combine(AppContext.BaseDirectory, "Assets", "html", "pup_map.html");
            if (File.Exists(htmlPath))
            {
                MapWebView.Source = new Uri(htmlPath);
            }
        }
        catch
        {
            // Ignore WebView2 runtime unavailability in headless environments
        }
    }
}
