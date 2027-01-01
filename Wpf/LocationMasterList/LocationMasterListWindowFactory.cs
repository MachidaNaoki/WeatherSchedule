using Application;
using Presentation;
using Wpf.Views;

namespace Wpf;

public sealed class LocationMasterListWindowFactory(
    IScopeFactory<ISearchLocationMastersUseCase> searchUseCaseScopeFactory,
    IScopeFactory<IDeleteLocationMasterUseCase> deleteUseCaseScopeFactory,
    LocationMasterRegistrationWindowFactory registrationWindowFactory)
{
    public async Task<LocationMasterListWindow> CreateAsync()
    {
        var viewModel = await LocationMasterListViewModel.CreateAsync(searchUseCaseScopeFactory, deleteUseCaseScopeFactory);

        return new LocationMasterListWindow(viewModel, registrationWindowFactory);
    }
}
