using System.Windows.Controls;
using System.Windows.Input;
using Presentation;

namespace Wpf.Views;

public partial class ScheduleView : UserControl
{
    public ScheduleView()
    {
        InitializeComponent();
    }

    private void ScheduleView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ScheduleViewModel viewModel)
        {
            viewModel.EditRequestedCommand.Execute(null);
        }
    }
}
