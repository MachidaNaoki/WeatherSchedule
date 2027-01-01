using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace Wpf.Views;

public partial class WeatherDataAttributionView : UserControl
{
    public WeatherDataAttributionView()
    {
        InitializeComponent();
    }

    // 既定のブラウザで開く
    private void OnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
