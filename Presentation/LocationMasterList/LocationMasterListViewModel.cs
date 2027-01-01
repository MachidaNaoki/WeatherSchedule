using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class LocationMasterListViewModel : ObservableObject
{
    private readonly IScopeFactory<ISearchLocationMastersUseCase> searchUseCaseScopeFactory;
    private readonly IScopeFactory<IDeleteLocationMasterUseCase> deleteUseCaseScopeFactory;

    [ObservableProperty]
    private IReadOnlyList<LocationMasterListItem> locationMasters = Array.Empty<LocationMasterListItem>();

    [ObservableProperty]
    private string searchKeyword = string.Empty;

    [ObservableProperty]
    private LocationMasterListItem? selectedLocationMaster;

    public event EventHandler? OpenLocationMasterRegistrationRequested;

    public event EventHandler<LocationMasterUpdateRequest>? OpenLocationMasterUpdateRequested;

    public event EventHandler<LocationMasterIdentity>? DeleteConfirmationRequested;

    public event EventHandler<string>? ErrorOccurred;

    private LocationMasterListViewModel(
        IScopeFactory<ISearchLocationMastersUseCase> searchUseCaseScopeFactory,
        IScopeFactory<IDeleteLocationMasterUseCase> deleteUseCaseScopeFactory)
    {
        this.searchUseCaseScopeFactory = searchUseCaseScopeFactory;
        this.deleteUseCaseScopeFactory = deleteUseCaseScopeFactory;
    }

    public static async Task<LocationMasterListViewModel> CreateAsync(
        IScopeFactory<ISearchLocationMastersUseCase> searchUseCaseScopeFactory,
        IScopeFactory<IDeleteLocationMasterUseCase> deleteUseCaseScopeFactory)
    {
        var viewModel = new LocationMasterListViewModel(searchUseCaseScopeFactory, deleteUseCaseScopeFactory);
        await viewModel.SearchAndBindAsync(string.Empty);
        return viewModel;
    }

    [RelayCommand]
    private async Task SearchButtonClicked()
    {
        await SearchAndBindAsync(SearchKeyword);
    }

    private async Task SearchAndBindAsync(string keyword)
    {
        SelectedLocationMaster = null;
        LocationMasters = Array.Empty<LocationMasterListItem>();
        await using var scope = searchUseCaseScopeFactory.Create();
        LocationMasters = (await scope.Instance.ExecuteAsync(keyword)).Select(LocationMasterListItem.From).ToList();
    }

    [RelayCommand]
    private void AddButtonClicked()
    {
        OpenLocationMasterRegistrationRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void UpdateButtonClicked()
    {
        if (SelectedLocationMaster is not null)
        {
            OpenLocationMasterUpdateRequested?.Invoke(this, new LocationMasterUpdateRequest(
                SelectedLocationMaster.Identity,
                SelectedLocationMaster.Coordinate));
        }
    }

    [RelayCommand]
    private void DeleteButtonClicked()
    {
        if (SelectedLocationMaster is not null)
        {
            DeleteConfirmationRequested?.Invoke(this, SelectedLocationMaster.Identity);
        }
    }

    public async Task DeleteAsync(LocationMasterIdentity identity)
    {
        DeleteLocationMasterResult result;
        await using (var scope = deleteUseCaseScopeFactory.Create())
        {
            result = await scope.Instance.ExecuteAsync(identity);
        }

        switch (result)
        {
            case DeleteLocationMasterSucceeded:
                break;
            case DeleteLocationMasterChangedByOthers:
                ErrorOccurred?.Invoke(this, "場所情報が他で変更されているため削除できませんでした。最新の情報を取得し直してください。");
                return;
        }

        await SearchAndBindAsync(SearchKeyword);
    }

    public async Task RefreshAfterUpdateAsync(LocationName locationName)
    {
        await SearchAndBindAsync(SearchKeyword);
        SelectedLocationMaster = LocationMasters.FirstOrDefault(item => item.Identity.Name == locationName);
    }

    public async Task RefreshAfterRegistrationAsync(LocationName locationName)
    {
        SearchKeyword = string.Empty;
        await SearchAndBindAsync(SearchKeyword);
        SelectedLocationMaster = LocationMasters.FirstOrDefault(item => item.Identity.Name == locationName);
    }
}
