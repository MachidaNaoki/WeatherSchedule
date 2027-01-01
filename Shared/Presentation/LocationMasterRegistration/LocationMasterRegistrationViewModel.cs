using System.Diagnostics;
using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class LocationMasterRegistrationViewModel(
    IScopeFactory<IRegisterLocationMasterUseCase> registerUseCaseScopeFactory,
    EditableLocationViewModel locationViewModel,
    GeoCoordinateInputViewModel coordinateViewModel)
{
    public EditableLocationViewModel LocationViewModel { get; } = locationViewModel;

    public GeoCoordinateInputViewModel CoordinateViewModel { get; } = coordinateViewModel;

    public event EventHandler<LocationName>? RegistrationSucceeded;

    public event EventHandler<string>? RegistrationFailed;

    [RelayCommand]
    private async Task RegisterButtonClicked()
    {
        LocationName? name = null;
        switch (LocationViewModel.BuildLocationName())
        {
            case LocationName created:
                name = created;
                break;
            case EmptyLocationName:
                RegistrationFailed?.Invoke(this, "場所名を入力してください。");
                return;
        }
        name = name ?? throw new UnreachableException();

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
            result = await scope.Instance.ExecuteAsync(name, coordinate);
        }

        switch (result)
        {
            case LocationMasterRegistrationSucceeded:
                RegistrationSucceeded?.Invoke(this, name);
                break;
            case LocationMasterRegistrationDuplicateName:
                RegistrationFailed?.Invoke(this, $"場所名「{name.Value}」は既に登録されています。");
                break;
        }
    }
}
