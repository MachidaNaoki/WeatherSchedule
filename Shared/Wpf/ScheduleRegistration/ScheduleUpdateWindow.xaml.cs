using System.Windows;
using System.Windows.Controls;
using Domain;
using Presentation;
using Wpf;

namespace Wpf.Views;

public partial class ScheduleUpdateWindow : Window
{
    public ScheduleUpdateWindow(
        ScheduleUpdateViewModel viewModel,
        UserControl inputView,
        ScheduleLocationInputViewModel locationInput,
        LocationMasterRegistrationWindowFactory registrationWindowFactory)
    {
        DataContext = viewModel;
        InitializeComponent();

        ScheduleInputHost.Content = inputView;

        viewModel.UpdateSucceeded += (_, _) => Close();
        viewModel.UpdateFailed += (_, message) => ShowError(message);
        viewModel.DeleteSucceeded += (_, _) => Close();
        viewModel.DeleteFailed += (_, message) => ShowError(message);

        viewModel.DeleteConfirmationRequested += async (_, _) =>
        {
            var result = MessageBox.Show(
                "この予定を削除しますか？",
                "確認",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                await viewModel.DeleteAsync();
            }
        };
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
