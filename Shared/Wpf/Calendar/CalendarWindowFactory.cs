using System.Windows;
using System.Windows.Controls;
using Application;
using Presentation;
using Wpf.Views;

namespace Wpf;

public sealed class CalendarWindowFactory(
    IScopeFactory<IGetSchedulesGroupedByLocationUseCase> getSchedulesUseCaseScopeFactory,
    LocationMasterListWindowFactory locationMasterListWindowFactory,
    ScheduleRegistrationWindowFactory scheduleRegistrationWindowFactory,
    TimeProvider timeProvider)
{
    public async Task<CalendarWindow> CreateAsync(IReadOnlyList<MenuItem> additionalMenuItems)
    {
        var columnHeaderViewModel = new ColumnHeaderViewModel(timeProvider) { FirstDay = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime) };
        var calendarViewModel = await CalendarViewModel.CreateAsync(getSchedulesUseCaseScopeFactory, columnHeaderViewModel);

        var window = new CalendarWindow(calendarViewModel, locationMasterListWindowFactory, scheduleRegistrationWindowFactory, additionalMenuItems);

        const double defaultDateColumnWidth = 80;
        var contentWidth = columnHeaderViewModel.RowHeaderWidthBoundary.Width
            + defaultDateColumnWidth * columnHeaderViewModel.DisplayDayCount
            + SystemParameters.VerticalScrollBarWidth;
        // Window.Widthはウィンドウ枠(境界線)を含む外寸なので、枠の分を加えて内側の表示幅を揃える。
        window.Width = contentWidth + SystemParameters.ResizeFrameVerticalBorderWidth * 2;

        return window;
    }
}
