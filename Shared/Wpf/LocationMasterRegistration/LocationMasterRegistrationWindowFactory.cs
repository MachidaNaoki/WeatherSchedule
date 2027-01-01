using Application;
using Domain;
using Presentation;
using Wpf.Views;

namespace Wpf;

public sealed class LocationMasterRegistrationWindowFactory(
    IScopeFactory<IRegisterLocationMasterUseCase> registerUseCaseScopeFactory,
    IScopeFactory<IUpdateLocationMasterUseCase> updateUseCaseScopeFactory)
{
    public LocationMasterRegistrationWindow Create()
    {
        var locationViewModel = new EditableLocationViewModel();
        var locationView = new EditableLocationView { DataContext = locationViewModel };
        var coordinateViewModel = new GeoCoordinateInputViewModel();
        var coordinateView = new GeoCoordinateInputView { DataContext = coordinateViewModel };
        var viewModel = new LocationMasterRegistrationViewModel(registerUseCaseScopeFactory, locationViewModel, coordinateViewModel);
        return new LocationMasterRegistrationWindow(viewModel, locationView, coordinateView);
    }

    public FixedNameLocationMasterRegistrationWindow CreateWithFixedName(LocationName locationName)
    {
        var locationViewModel = new ReadOnlyLocationViewModel(locationName);
        var locationView = new ReadOnlyLocationView { DataContext = locationViewModel };
        var coordinateViewModel = new GeoCoordinateInputViewModel();
        var coordinateView = new GeoCoordinateInputView { DataContext = coordinateViewModel };
        var viewModel = new FixedNameLocationMasterRegistrationViewModel(registerUseCaseScopeFactory, locationName, coordinateViewModel);
        return new FixedNameLocationMasterRegistrationWindow(viewModel, locationView, coordinateView);
    }

    public LocationMasterUpdateWindow CreateForUpdate(LocationMasterIdentity identity, GeoCoordinate coordinate)
    {
        var locationViewModel = new ReadOnlyLocationViewModel(identity.Name);
        var locationView = new ReadOnlyLocationView { DataContext = locationViewModel };
        var coordinateViewModel = new GeoCoordinateInputViewModel(coordinate.Latitude.Value, coordinate.Longitude.Value);
        var coordinateView = new GeoCoordinateInputView { DataContext = coordinateViewModel };
        var viewModel = new LocationMasterUpdateViewModel(updateUseCaseScopeFactory, identity, coordinateViewModel);
        return new LocationMasterUpdateWindow(viewModel, locationView, coordinateView);
    }
}
