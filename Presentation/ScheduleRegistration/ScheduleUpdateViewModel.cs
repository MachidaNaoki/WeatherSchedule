using System.Diagnostics;
using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class ScheduleUpdateViewModel(
    IScopeFactory<UpdateScheduleUseCase> updateUseCaseScopeFactory,
    IScopeFactory<DeleteScheduleUseCase> deleteUseCaseScopeFactory,
    ScheduleIdentity identity,
    ScheduleTitleDescriptionInputViewModel titleDescriptionInput,
    SchedulePeriodInputViewModel periodInput,
    ScheduleLocationInputViewModel locationInput,
    WarningConditionTableViewModel warningConditions)
{
    public event EventHandler? UpdateSucceeded;

    public event EventHandler<string>? UpdateFailed;

    public event EventHandler? DeleteConfirmationRequested;

    public event EventHandler? DeleteSucceeded;

    public event EventHandler<string>? DeleteFailed;

    [RelayCommand]
    private async Task UpdateButtonClicked()
    {
        SchedulePeriod? period = null;
        switch (periodInput.BuildPeriod())
        {
            case SchedulePeriod created:
                period = created;
                break;
            case SchedulePeriodStartAfterEnd:
                UpdateFailed?.Invoke(this, "終了日時は開始日時以降にしてください。");
                return;
        }
        period = period ?? throw new UnreachableException();

        WeatherWarningConditions? warningConditionsValue = null;
        switch (warningConditions.BuildWarningConditions())
        {
            case WeatherWarningConditions created:
                warningConditionsValue = created;
                break;
            case WarningConditionInputDuplicateOffset:
                UpdateFailed?.Invoke(this, "警告条件の日付が重複しています。");
                return;
        }
        warningConditionsValue = warningConditionsValue ?? throw new UnreachableException();

        var title = titleDescriptionInput.BuildTitle();
        var location = locationInput.BuildLocation();
        var description = titleDescriptionInput.BuildDescription();
        UpdateScheduleResult result;
        await using (var scope = updateUseCaseScopeFactory.Create())
        {
            result = await scope.Instance.ExecuteAsync(identity, title, period, location, description, warningConditionsValue);
        }

        switch (result)
        {
            case UpdateScheduleSucceeded:
                UpdateSucceeded?.Invoke(this, EventArgs.Empty);
                break;
            case UpdateScheduleChangedByOthers:
                UpdateFailed?.Invoke(this, "予定が他で変更されているため保存できませんでした。最新の情報を取得し直してください。");
                break;
        }
    }

    [RelayCommand]
    private void DeleteButtonClicked()
    {
        DeleteConfirmationRequested?.Invoke(this, EventArgs.Empty);
    }

    public async Task DeleteAsync()
    {
        DeleteScheduleResult result;
        await using (var scope = deleteUseCaseScopeFactory.Create())
        {
            result = await scope.Instance.ExecuteAsync(identity);
        }

        switch (result)
        {
            case DeleteScheduleSucceeded:
                DeleteSucceeded?.Invoke(this, EventArgs.Empty);
                break;
            case DeleteScheduleChangedByOthers:
                DeleteFailed?.Invoke(this, "予定が他で変更されているため削除できませんでした。最新の情報を取得し直してください。");
                break;
        }
    }
}
