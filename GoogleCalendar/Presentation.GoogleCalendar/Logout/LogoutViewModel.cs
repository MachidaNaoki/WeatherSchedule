using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Presentation;

public partial class LogoutViewModel(IScopeFactory<ILogoutUseCase> logoutUseCaseScopeFactory) : ObservableObject
{
    public event EventHandler? LogoutConfirmationRequested;

    [RelayCommand]
    private void LogoutMenuItemClicked()
    {
        LogoutConfirmationRequested?.Invoke(this, EventArgs.Empty);
    }

    public async Task LogoutAsync()
    {
        await using var scope = logoutUseCaseScopeFactory.Create();
        await scope.Instance.ExecuteAsync();
    }
}
