using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Application;
using Presentation;
using Wpf;

namespace Wpf.Views;

public partial class CalendarWindow : Window
{
    public CalendarWindow(
        CalendarViewModel calendarViewModel,
        LocationMasterListWindowFactory locationMasterListWindowFactory,
        ScheduleRegistrationWindowFactory scheduleRegistrationWindowFactory,
        IReadOnlyList<MenuItem> additionalMenuItems)
    {
        DataContext = calendarViewModel;
        InitializeComponent();
        foreach (var menuItem in additionalMenuItems)
        {
            MainMenu.Items.Add(menuItem);
        }

        calendarViewModel.ScheduleEditRequested += async (_, request) =>
        {
            ScheduleUpdateWindow? window = null;
            switch (await scheduleRegistrationWindowFactory.CreateForUpdateAsync(request.ScheduleId))
            {
                case ScheduleUpdateWindow value:
                    window = value;
                    break;
                case GetScheduleNotFound:
                    ShowError("予定が他で削除されているため開けませんでした。");
                    return;
            }
            window = window ?? throw new UnreachableException();

            window.ShowDialog();
            await calendarViewModel.ScheduleEditWindowClosedAsync();
        };

        calendarViewModel.OpenLocationMasterRequested += async (_, _) =>
        {
            var window = await locationMasterListWindowFactory.CreateAsync();
            window.ShowDialog();
            await calendarViewModel.LocationMasterWindowClosedAsync();
        };
        calendarViewModel.OpenScheduleRegistrationRequested += async (_, _) =>
        {
            var window = await scheduleRegistrationWindowFactory.CreateAsync();
            window.ShowDialog();
            await calendarViewModel.ScheduleRegistrationWindowClosedAsync();
        };
    }

    private void ShowError(string message) => MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
}
