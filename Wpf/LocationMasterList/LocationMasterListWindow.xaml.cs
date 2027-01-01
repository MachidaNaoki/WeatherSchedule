using System.Windows;
using Presentation;
using Wpf;

namespace Wpf.Views;

public partial class LocationMasterListWindow : Window
{
    public LocationMasterListWindow(
        LocationMasterListViewModel viewModel,
        LocationMasterRegistrationWindowFactory registrationWindowFactory)
    {
        DataContext = viewModel;
        InitializeComponent();

        viewModel.OpenLocationMasterRegistrationRequested += async (_, _) =>
        {
            var window = registrationWindowFactory.Create();
            window.ShowDialog();
            if (window.RegisteredLocationName is not null)
            {
                await viewModel.RefreshAfterRegistrationAsync(window.RegisteredLocationName);
            }
        };

        viewModel.OpenLocationMasterUpdateRequested += async (_, request) =>
        {
            var window = registrationWindowFactory.CreateForUpdate(
                request.Identity, request.Coordinate);
            window.ShowDialog();
            if (window.UpdatedLocationName is not null)
            {
                await viewModel.RefreshAfterUpdateAsync(window.UpdatedLocationName);
            }
        };

        viewModel.ErrorOccurred += (_, message) => ShowError(message);

        viewModel.DeleteConfirmationRequested += async (_, identity) =>
        {
            var result = MessageBox.Show(
                $"「{identity.Name.Value}」を削除しますか？",
                "確認",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                await viewModel.DeleteAsync(identity);
            }
        };
    }

    private void ShowError(string message) =>
        MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
}
