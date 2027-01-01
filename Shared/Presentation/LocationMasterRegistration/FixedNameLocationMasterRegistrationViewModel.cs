using System.Diagnostics;
using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class FixedNameLocationMasterRegistrationViewModel(
    IScopeFactory<IRegisterLocationMasterUseCase> registerUseCaseScopeFactory,
    LocationName locationName,
    GeoCoordinateInputViewModel coordinateViewModel)
{
    public GeoCoordinateInputViewModel CoordinateViewModel { get; } = coordinateViewModel;

    public event EventHandler<LocationName>? RegistrationSucceeded;

    public event EventHandler<string>? RegistrationFailed;

    [RelayCommand]
    private async Task RegisterButtonClicked()
    {
        GeoCoordinate? coordinate = null;
        switch (CoordinateViewModel.BuildCoordinate())
        {
            case GeoCoordinate created:
                coordinate = created;
                break;
            case GeoCoordinateInputMissing:
                RegistrationFailed?.Invoke(this, "緯度経度を入力してください。");
                return;
        }
        coordinate = coordinate ?? throw new UnreachableException();

        LocationMasterRegistrationResult result;
        await using (var scope = registerUseCaseScopeFactory.Create())
        {
            result = await scope.Instance.ExecuteAsync(locationName, coordinate);
        }

        switch (result)
        {
            case LocationMasterRegistrationSucceeded:
                RegistrationSucceeded?.Invoke(this, locationName);
                break;
            case LocationMasterRegistrationDuplicateName:
                RegistrationFailed?.Invoke(this, $"場所名「{locationName.Value}」は既に登録されています。");
                break;
        }
    }
}
