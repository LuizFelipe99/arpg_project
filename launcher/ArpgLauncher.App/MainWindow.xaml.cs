using System.Windows;

namespace ArpgLauncher.App;

public partial class MainWindow : Window
{
    private readonly LauncherViewModel _viewModel;

    public MainWindow(LauncherViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }

    private async void HandleLoaded(object sender, RoutedEventArgs arguments)
    {
        Follow(await _viewModel.InitializeAsync());
    }

    private async void HandlePlayClick(object sender, RoutedEventArgs arguments)
    {
        Follow(await _viewModel.PlayAsync());
    }

    private void HandleMinimizeClick(object sender, RoutedEventArgs arguments)
    {
        WindowState = WindowState.Minimized;
    }

    private void HandleCloseClick(object sender, RoutedEventArgs arguments)
    {
        Close();
    }

    private void Follow(LauncherOutcome outcome)
    {
        if (outcome == LauncherOutcome.StayOpen)
        {
            return;
        }

        if (outcome == LauncherOutcome.Restart)
        {
            App.Restart();
            return;
        }

        Close();
    }
}
