using CommunityToolkit.Mvvm.ComponentModel;

namespace Presentation;

public partial class ColumnWidthViewModel : ObservableObject
{
    [ObservableProperty]
    private double width;
}
