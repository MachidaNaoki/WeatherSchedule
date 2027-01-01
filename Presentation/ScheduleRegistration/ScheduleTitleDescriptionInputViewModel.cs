using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public partial class ScheduleTitleDescriptionInputViewModel : ObservableObject
{
    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    public ScheduleTitleDescriptionInputViewModel()
    {
    }

    public ScheduleTitleDescriptionInputViewModel(ScheduleTitle? title, ScheduleDescription description)
    {
        this.title = title?.Value ?? string.Empty;
        this.description = description.Value;
    }

    public ScheduleTitle? BuildTitle()
        => ScheduleTitle.Create(Title) switch
        {
            ScheduleTitle created => created,
            EmptyScheduleTitle => null,
        };

    public ScheduleDescription BuildDescription() => new(Description);
}
