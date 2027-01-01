using System.Windows;
using System.Windows.Controls;
using Domain;
using Presentation;

namespace Wpf.Views;

public partial class LocationMasterRegistrationWindow : Window
{
    public LocationName? RegisteredLocationName { get; private set; }

    public LocationMasterRegistrationWindow(LocationMasterRegistrationViewModel viewModel, UserControl locationView, UserControl coordinateView)
    {
        DataContext = viewModel;
        InitializeComponent();

        LocationInputHost.Content = locationView;
        CoordinateInputHost.Content = coordinateView;

        viewModel.RegistrationSucceeded += (_, locationName) =>
        {
            RegisteredLocationName = locationName;
            Close();
        };
        viewModel.RegistrationFailed += (_, message) =>
            MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        viewModel.CoordinateViewModel.ValidationFailed += (_, message) =>
            MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
