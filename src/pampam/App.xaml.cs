using System.Configuration;
using System.Data;
using System.Windows;

namespace Pampam;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    public App()
    {
        DispatcherUnhandledException += (sender, args) =>
        {
            System.Windows.MessageBox.Show(
                $"Terjadi kesalahan aplikasi:\n\n{args.Exception.Message}\n\n{args.Exception}",
                "Pampam - Unhandled Exception",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"Fatal error:\n\n{ex.Message}\n\n{ex}",
                    "Pampam - Fatal Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var mainWindow = new MainWindow();
        mainWindow.Show();
    }
}

