using System.Windows;
using System.Windows.Controls;

namespace Wpf.Views;

public partial class GeoCoordinateInputView : UserControl
{
    public GeoCoordinateInputView()
    {
        InitializeComponent();
    }

    private void PasteButton_Click(object sender, RoutedEventArgs e)
    {
        CoordinateTextBox.Text = Clipboard.GetText();
        CoordinateTextBox.Focus();
        CoordinateTextBox.CaretIndex = CoordinateTextBox.Text.Length;
    }
}
