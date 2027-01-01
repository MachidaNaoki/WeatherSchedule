using CommunityToolkit.Mvvm.ComponentModel;

namespace Presentation;

public partial class RowHeightViewModel : ObservableObject
{
    [ObservableProperty]
    private double height;
}
