using System;
using System.Windows;
using System.Windows.Controls;
using IskolarsSaanTayo.Views.Auth;

namespace IskolarsSaanTayo;

public partial class MainWindow : Window
{
    public const double AuthWidth = 420;
    public const double AuthHeight = 720;

    public static MainWindow? Instance { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;
        SetAuthWindowSize();
        NavigateTo(new AccountSelectView());
    }

    public void NavigateTo(UserControl view)
    {
        RootContent.Content = view;
    }

    public void SetAuthWindowSize()
    {
        WindowState = WindowState.Normal;
        Width = AuthWidth;
        Height = AuthHeight;
        ResizeMode = ResizeMode.NoResize;
    }

    public void SetDashboardWindowSize()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            WindowState = WindowState.Maximized;
            ResizeMode = ResizeMode.NoResize;
        }));
    }
}
