using System.Diagnostics;
using System.Windows;
using Application;
using Presentation;
using Wpf;

namespace Wpf.Views;

public partial class CalendarWindow : Window
{
    public CalendarWindow(
        CalendarViewModel calendarViewModel,
        LocationMasterListWindowFactory locationMasterListWindowFactory,
        ScheduleRegistrationWindowFactory scheduleRegistrationWindowFactory)
    {
        DataContext = calendarViewModel;
        InitializeComponent();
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

        calendarViewModel.LogoutConfirmationRequested += async (_, _) =>
        {
            var result = MessageBox.Show(
                "ログアウトすると、次回起動時に再度ログインが必要になります。ログアウトしますか？",
                "確認",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                // 失敗(トークン失効APIの失敗など)は想定外なので、catchせずグローバル例外ハンドラに任せる。
                // 失敗した場合はCloseまで進まないため、カレンダー画面は開いたまま残る。
                await calendarViewModel.LogoutAsync();
                Close();
            }
        };
    }

    private void ShowError(string message) => MessageBox.Show(message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
}
