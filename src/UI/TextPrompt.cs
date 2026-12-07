using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SmartHospital.UI;

/// <summary>Tek satırlık metin isteyen küçük pencere.</summary>
internal static class TextPrompt
{
    public static string? Show(Window? owner, string title, string message, string initial)
    {
        var box = new TextBox { Text = initial, Margin = new Thickness(0, 8, 0, 10), MinWidth = 320 };
        var ok = new Button { Content = "Kaydet", IsDefault = true, MinWidth = 80 };
        var cancel = new Button { Content = "Vazgeç", IsCancel = true, MinWidth = 80 };
        var window = new Window
        {
            Title = title,
            Owner = owner,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Background = (Brush)Application.Current.Resources["PanelBg"],
            Foreground = (Brush)Application.Current.Resources["TextMain"],
            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 360 },
                    box,
                    new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { ok, cancel } }
                }
            }
        };
        ok.Click += (_, _) => window.DialogResult = true;
        box.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return window.ShowDialog() == true ? box.Text.Trim() : null;
    }
}
