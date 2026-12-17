using System.Diagnostics;
using System.Windows;
using Frostbyt3.RokuRemote.Source.ViewModels;

namespace Frostbyt3.RokuRemote;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();

        DataContext = _viewModel;

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        Loaded -= MainWindow_Loaded;

        try
        {
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Application initialization failed: {ex}");

            MessageBox.Show(
                this,
                "Unable to initialize Frostbyt3 Roku Remote.",
                "Initialization Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }
}