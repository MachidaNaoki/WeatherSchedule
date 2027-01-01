using System.Diagnostics;
using Application;
using Domain;
using Presentation;
using Wpf.Views;

namespace Wpf;

public sealed class ScheduleRegistrationWindowFactory(
    IScopeFactory<RegisterScheduleUseCase> registerUseCaseScopeFactory,
    IScopeFactory<UpdateScheduleUseCase> updateUseCaseScopeFactory,
    IScopeFactory<DeleteScheduleUseCase> deleteUseCaseScopeFactory,
    IScopeFactory<GetScheduleLocationsUseCase> getLocationsUseCaseScopeFactory,
    IScopeFactory<GetScheduleUseCase> getScheduleUseCaseScopeFactory,
    IScopeFactory<GetLocationWeatherUseCase> getLocationWeatherUseCaseScopeFactory,
    LocationMasterRegistrationWindowFactory registrationWindowFactory,
    TimeProvider timeProvider)
{
    public async Task<ScheduleRegistrationWindow> CreateAsync()
    {
        var locationInput = await ScheduleLocationInputViewModel.CreateAsync(getLocationsUseCaseScopeFactory);
        var periodInput = SchedulePeriodInputViewModel.CreateDefault(timeProvider.GetLocalNow().DateTime);
        var titleDescriptionInput = new ScheduleTitleDescriptionInputViewModel();
        var weatherInput = await ScheduleWeatherViewModel.CreateAsync(getLocationWeatherUseCaseScopeFactory, periodInput, locationInput);
        var inputView = new ScheduleInputView(titleDescriptionInput, periodInput, locationInput, weatherInput);
        var viewModel = new ScheduleRegistrationViewModel(registerUseCaseScopeFactory, titleDescriptionInput, periodInput, locationInput);

        return new ScheduleRegistrationWindow(viewModel, inputView, locationInput, registrationWindowFactory);
    }

    public async Task<CreateScheduleUpdateWindowResult> CreateForUpdateAsync(ScheduleId scheduleId)
    {
        GetScheduleResult getResult;
        await using (var scope = getScheduleUseCaseScopeFactory.Create())
        {
            getResult = await scope.Instance.ExecuteAsync(scheduleId);
        }

        ScheduleDetailDto? detail = null;
        switch (getResult)
        {
            case ScheduleDetailDto value:
                detail = value;
                break;
            case GetScheduleNotFound error:
                return error;
        }
        detail = detail ?? throw new UnreachableException();

        var locationInput = await ScheduleLocationInputViewModel.CreateAsync(getLocationsUseCaseScopeFactory, detail.Location);
        var periodInput = new SchedulePeriodInputViewModel(detail.Period);
        var titleDescriptionInput = new ScheduleTitleDescriptionInputViewModel(detail.Title, detail.Description);
        var weatherInput = await ScheduleWeatherViewModel.CreateAsync(getLocationWeatherUseCaseScopeFactory, periodInput, locationInput);
        var inputView = new ScheduleInputView(titleDescriptionInput, periodInput, locationInput, weatherInput);
        var viewModel = new ScheduleUpdateViewModel(updateUseCaseScopeFactory, deleteUseCaseScopeFactory, detail.Identity, titleDescriptionInput, periodInput, locationInput);

        return new ScheduleUpdateWindow(viewModel, inputView, locationInput, registrationWindowFactory);
    }
}

public union CreateScheduleUpdateWindowResult(ScheduleUpdateWindow, GetScheduleNotFound);
