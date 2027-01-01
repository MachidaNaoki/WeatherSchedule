using System.Windows;
using System.Windows.Controls;
using Presentation;

namespace Wpf.Views;

// カレンダー画面のメニューに足す、ログアウトの項目。ログアウトすると、自分が載っている画面を閉じる。
public partial class LogoutMenuItem : MenuItem
{
    public LogoutMenuItem(LogoutViewModel logoutViewModel)
    {
        DataContext = logoutViewModel;
        InitializeComponent();
        logoutViewModel.LogoutConfirmationRequested += async (_, _) =>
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
                await logoutViewModel.LogoutAsync();
                Window.GetWindow(this)!.Close();
            }
        };
    }
}
