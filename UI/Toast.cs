using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace IskolarsSaanTayo.UI;

public static class Toast
{
    public static void Show(string message)
    {
        var window = Application.Current?.MainWindow;
        if (window == null || !window.IsVisible)
        {
            return;
        }

        var border = new Border
        {
            Background = Brushes.Black,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10),
            Child = new TextBlock
            {
                Text = message,
                Foreground = Brushes.White,
                FontSize = 13
            }
        };

        var popup = new Popup
        {
            Child = border,
            StaysOpen = false,
            AllowsTransparency = true,
            PlacementTarget = window,
            Placement = PlacementMode.Center,
            IsOpen = true
        };

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        timer.Tick += (_, _) =>
        {
            popup.IsOpen = false;
            timer.Stop();
        };
        timer.Start();
    }
}
