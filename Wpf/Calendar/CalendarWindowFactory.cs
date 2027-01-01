using System.Windows;
using Application;
using Presentation;
using Wpf.Views;

namespace Wpf;

public sealed class CalendarWindowFactory(
    IScopeFactory<IGetSchedulesGroupedByLocationUseCase> getSchedulesUseCaseScopeFactory,
    IScopeFactory<ILogoutUseCase> logoutUseCaseScopeFactory,
    LocationMasterListWindowFactory locationMasterListWindowFactory,
    ScheduleRegistrationWindowFactory scheduleRegistrationWindowFactory,
    TimeProvider timeProvider)
{
    public async Task<CalendarWindow> CreateAsync()
    {
        var columnHeaderViewModel = new ColumnHeaderViewModel(timeProvider) { FirstDay = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime) };
        var calendarViewModel = await CalendarViewModel.CreateAsync(getSchedulesUseCaseScopeFactory, logoutUseCaseScopeFactory, columnHeaderViewModel);

        var window = new CalendarWindow(calendarViewModel, locationMasterListWindowFactory, scheduleRegistrationWindowFactory);

        const double defaultDateColumnWidth = 80;
        var contentWidth = columnHeaderViewModel.RowHeaderWidthBoundary.Width
            + defaultDateColumnWidth * columnHeaderViewModel.DisplayDayCount
            + SystemParameters.VerticalScrollBarWidth;
        // Window.Widthはウィンドウ枠(境界線)を含む外寸なので、枠の分を加えて内側の表示幅を揃える。
        window.Width = contentWidth + SystemParameters.ResizeFrameVerticalBorderWidth * 2;

        return window;
    }
}
