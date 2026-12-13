using System.Windows;
using System.Windows.Controls;
using Domain;
using Presentation;

namespace Wpf.Views;

public partial class FixedNameLocationMasterRegistrationWindow : Window
{
    public LocationName? RegisteredLocationName { get; private set; }

    public FixedNameLocationMasterRegistrationWindow(FixedNameLocationMasterRegistrationViewModel viewModel, UserControl locationView, UserControl coordinateView)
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
