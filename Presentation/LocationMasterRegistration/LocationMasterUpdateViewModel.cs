using System.Diagnostics;
using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class LocationMasterUpdateViewModel(
    IScopeFactory<IUpdateLocationMasterUseCase> updateUseCaseScopeFactory,
    LocationMasterIdentity identity,
    GeoCoordinateInputViewModel coordinateViewModel)
{
    public GeoCoordinateInputViewModel CoordinateViewModel { get; } = coordinateViewModel;

    public event EventHandler<LocationName>? UpdateSucceeded;

    public event EventHandler<string>? UpdateFailed;

    [RelayCommand]
    private async Task UpdateButtonClicked()
    {
        GeoCoordinate? coordinate = null;
        switch (CoordinateViewModel.BuildCoordinate())
        {
            case GeoCoordinate created:
                coordinate = created;
                break;
            case GeoCoordinateInputMissing:
                UpdateFailed?.Invoke(this, "緯度経度を入力してください。");
                return;
        }
        coordinate = coordinate ?? throw new UnreachableException();

        UpdateLocationMasterResult result;
        await using (var scope = updateUseCaseScopeFactory.Create())
        {
            result = await scope.Instance.ExecuteAsync(identity, coordinate);
        }

        switch (result)
        {
            case UpdateLocationMasterSucceeded:
                UpdateSucceeded?.Invoke(this, identity.Name);
                break;
            case UpdateLocationMasterChangedByOthers:
                UpdateFailed?.Invoke(this, "場所情報が他で変更されているため保存できませんでした。最新の情報を取得し直してください。");
                break;
        }
    }
}
