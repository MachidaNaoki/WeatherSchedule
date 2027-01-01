using System.Diagnostics;
using Application;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class ScheduleRegistrationViewModel(
    IScopeFactory<RegisterScheduleUseCase> registerUseCaseScopeFactory,
    ScheduleTitleDescriptionInputViewModel titleDescriptionInput,
    SchedulePeriodInputViewModel periodInput,
    ScheduleLocationInputViewModel locationInput)
{
    public event EventHandler? RegistrationSucceeded;

    public event EventHandler<string>? RegistrationFailed;

    [RelayCommand]
    private async Task RegisterButtonClicked()
    {
        SchedulePeriod? period = null;
        switch (periodInput.BuildPeriod())
        {
            case SchedulePeriod created:
                period = created;
                break;
            case SchedulePeriodStartAfterEnd:
                RegistrationFailed?.Invoke(this, "終了日時は開始日時以降にしてください。");
                return;
        }
        period = period ?? throw new UnreachableException();

        var title = titleDescriptionInput.BuildTitle();
        var location = locationInput.BuildLocation();
        var description = titleDescriptionInput.BuildDescription();
        await using (var scope = registerUseCaseScopeFactory.Create())
        {
            await scope.Instance.ExecuteAsync(title, period, location, description);
        }

        RegistrationSucceeded?.Invoke(this, EventArgs.Empty);
    }
}
