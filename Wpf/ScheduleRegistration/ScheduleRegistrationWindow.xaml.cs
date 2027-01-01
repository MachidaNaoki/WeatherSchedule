using System.Windows;
using System.Windows.Controls;
using Domain;
using Presentation;
using Wpf;

namespace Wpf.Views;

public partial class ScheduleRegistrationWindow : Window
{
    public ScheduleRegistrationWindow(
        ScheduleRegistrationViewModel viewModel,
        UserControl inputView,
        ScheduleLocationInputViewModel locationInput,
        LocationMasterRegistrationWindowFactory registrationWindowFactory)
    {
        DataContext = viewModel;
        InitializeComponent();

        ScheduleInputHost.Content = inputView;

        viewModel.RegistrationSucceeded += (_, _) => Close();
        viewModel.RegistrationFailed += (_, message) => ShowError(message);
        locationInput.OpenLocationMasterRegistrationRequested += async (_, locationName) =>
        {
            var window = registrationWindowFactory.CreateWithFixedName(new LocationName(locationName));
            window.ShowDialog();
            if (window.RegisteredLocationName is not null)
            {
                await locationInput.RefreshLocationNamesAsync();
            }
        };
    }

    private void ShowError(string message) =>
        MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
}
