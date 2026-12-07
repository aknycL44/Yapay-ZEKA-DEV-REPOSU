using System.Windows;
using System.Windows.Threading;

namespace SmartHospital.UI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnUnhandled;
        base.OnStartup(e);
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show($"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}", "Akıllı Hastane", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
