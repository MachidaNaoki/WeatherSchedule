using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class ScheduleLocationInputViewModel : ObservableObject
{
    private readonly IScopeFactory<IGetScheduleLocationsUseCase> getLocationsUseCaseScopeFactory;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddLocationButtonClickedCommand))]
    private string location = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddLocationButtonClickedCommand))]
    private IReadOnlyList<string> locationNames = Array.Empty<string>();

    private ScheduleLocationInputViewModel(IScopeFactory<IGetScheduleLocationsUseCase> getLocationsUseCaseScopeFactory, LocationName? initialLocation)
    {
        this.getLocationsUseCaseScopeFactory = getLocationsUseCaseScopeFactory;
        location = initialLocation?.Value ?? string.Empty;
    }

    public event EventHandler? Changed;

    public event EventHandler<string>? OpenLocationMasterRegistrationRequested;

    public static async Task<ScheduleLocationInputViewModel> CreateAsync(
        IScopeFactory<IGetScheduleLocationsUseCase> getLocationsUseCaseScopeFactory,
        LocationName? initialLocation = null)
    {
        var viewModel = new ScheduleLocationInputViewModel(getLocationsUseCaseScopeFactory, initialLocation);
        await viewModel.LoadLocationNamesAsync();
        return viewModel;
    }

    public async Task RefreshLocationNamesAsync()
    {
        await LoadLocationNamesAsync();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public LocationName? BuildLocation()
        => LocationName.Create(Location) switch
        {
            LocationName name => name,
            EmptyLocationName => null,
        };

    private async Task LoadLocationNamesAsync()
    {
        await using var scope = getLocationsUseCaseScopeFactory.Create();
        LocationNames = (await scope.Instance.ExecuteAsync()).Select(name => name.Value).ToList();
    }

    private bool CanAddLocation()
        => LocationName.Create(Location) switch
        {
            LocationName => !LocationNames.Contains(Location),
            EmptyLocationName => false,
        };

    [RelayCommand(CanExecute = nameof(CanAddLocation))]
    private void AddLocationButtonClicked()
    {
        OpenLocationMasterRegistrationRequested?.Invoke(this, Location);
    }

    partial void OnLocationChanged(string value)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
