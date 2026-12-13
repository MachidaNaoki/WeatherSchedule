using System.Windows;
using Presentation;

namespace Wpf.Views;

public partial class LoginWaitingWindow : Window
{
    public LoginWaitingWindow(LoginWaitingViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();

        viewModel.LoginSucceeded += (_, _) => Close();

        // async voidで受け、想定外の例外をDispatcher経由でグローバル例外ハンドラに届ける(結果を捨てると例外が消えるため)。
        ContentRendered += async (_, _) => await viewModel.StartLoginAsync();
    }
}
