using System.Windows;
using System.Windows.Controls;
using Domain;
using Presentation;

namespace Wpf.Views;

public partial class LocationMasterUpdateWindow : Window
{
    public LocationName? UpdatedLocationName { get; private set; }

    public LocationMasterUpdateWindow(LocationMasterUpdateViewModel viewModel, UserControl locationView, UserControl coordinateView)
    {
        DataContext = viewModel;
        InitializeComponent();

        LocationInputHost.Content = locationView;
        CoordinateInputHost.Content = coordinateView;

        viewModel.UpdateSucceeded += (_, locationName) =>
        {
            UpdatedLocationName = locationName;
            Close();
        };
        viewModel.UpdateFailed += (_, message) =>
            MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        viewModel.CoordinateViewModel.ValidationFailed += (_, message) =>
            MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
