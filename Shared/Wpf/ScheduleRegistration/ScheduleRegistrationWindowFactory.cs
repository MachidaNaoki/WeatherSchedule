using System.Diagnostics;
using Application;
using Domain;
using Presentation;
using Wpf.Views;

namespace Wpf;

public sealed class ScheduleRegistrationWindowFactory(
    IScopeFactory<IRegisterScheduleUseCase> registerUseCaseScopeFactory,
    IScopeFactory<IUpdateScheduleUseCase> updateUseCaseScopeFactory,
    IScopeFactory<IDeleteScheduleUseCase> deleteUseCaseScopeFactory,
    IScopeFactory<IGetScheduleLocationsUseCase> getLocationsUseCaseScopeFactory,
    IScopeFactory<IGetScheduleUseCase> getScheduleUseCaseScopeFactory,
    IScopeFactory<IGetLocationWeatherUseCase> getLocationWeatherUseCaseScopeFactory,
    LocationMasterRegistrationWindowFactory registrationWindowFactory,
    TimeProvider timeProvider)
{
    public async Task<ScheduleRegistrationWindow> CreateAsync()
    {
        var locationInput = await ScheduleLocationInputViewModel.CreateAsync(getLocationsUseCaseScopeFactory);
        var periodInput = SchedulePeriodInputViewModel.CreateDefault(timeProvider.GetLocalNow().DateTime);
        var titleDescriptionInput = new ScheduleTitleDescriptionInputViewModel();
        var weathers = new LocationWeathers(getLocationWeatherUseCaseScopeFactory);
        var warningConditions = new WarningConditionTableViewModel(periodInput, weathers);
        // 期間・場所・警告条件のOffsetの変更イベントを購読して自分で天気を取り直すため、生成するだけで参照は持たない
        await WeatherRefreshInstructionViewModel.CreateAsync(periodInput, locationInput, warningConditions, weathers);
        var weatherDisplay = new ScheduleWeatherDisplayViewModel(weathers, periodInput);
        var inputView = new ScheduleInputView(titleDescriptionInput, periodInput, locationInput, weatherDisplay, warningConditions);
        var viewModel = new ScheduleRegistrationViewModel(registerUseCaseScopeFactory, titleDescriptionInput, periodInput, locationInput, warningConditions);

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
        var weathers = new LocationWeathers(getLocationWeatherUseCaseScopeFactory);
        var warningConditions = new WarningConditionTableViewModel(periodInput, weathers);
        warningConditions.LoadWarningConditions(detail.WarningConditions);
        // 期間・場所・警告条件のOffsetの変更イベントを購読して自分で天気を取り直すため、生成するだけで参照は持たない
        await WeatherRefreshInstructionViewModel.CreateAsync(periodInput, locationInput, warningConditions, weathers);
        var weatherDisplay = new ScheduleWeatherDisplayViewModel(weathers, periodInput);
        var inputView = new ScheduleInputView(titleDescriptionInput, periodInput, locationInput, weatherDisplay, warningConditions);
        var viewModel = new ScheduleUpdateViewModel(updateUseCaseScopeFactory, deleteUseCaseScopeFactory, detail.Identity, titleDescriptionInput, periodInput, locationInput, warningConditions);

        return new ScheduleUpdateWindow(viewModel, inputView, locationInput, registrationWindowFactory);
    }
}

public union CreateScheduleUpdateWindowResult(ScheduleUpdateWindow, GetScheduleNotFound);
