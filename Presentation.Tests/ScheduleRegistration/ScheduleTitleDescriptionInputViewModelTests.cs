using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleTitleDescriptionInputViewModelTests
{
    [Fact]
    public void 初期値を指定して生成するとTitleとDescriptionに設定される()
    {
        var viewModel = new ScheduleTitleDescriptionInputViewModel(new ScheduleTitle("会議"), new ScheduleDescription("詳細"));

        Assert.Equal("会議", viewModel.Title);
        Assert.Equal("詳細", viewModel.Description);
    }

    [Fact]
    public void タイトルを入力するとBuildTitleはその値を返す()
    {
        var viewModel = new ScheduleTitleDescriptionInputViewModel
        {
            Title = "会議",
        };

        Assert.Equal(new ScheduleTitle("会議"), viewModel.BuildTitle());
    }

    [Fact]
    public void タイトルが空の場合BuildTitleはnullを返す()
    {
        var viewModel = new ScheduleTitleDescriptionInputViewModel
        {
            Title = string.Empty,
        };

        Assert.Null(viewModel.BuildTitle());
    }

    [Fact]
    public void タイトル無しを初期値に指定して生成するとTitleは空文字になる()
    {
        var viewModel = new ScheduleTitleDescriptionInputViewModel(null, new ScheduleDescription("詳細"));

        Assert.Equal(string.Empty, viewModel.Title);
    }

    [Fact]
    public void 説明を入力するとBuildDescriptionはその値を返す()
    {
        var viewModel = new ScheduleTitleDescriptionInputViewModel
        {
            Description = "詳細",
        };

        Assert.Equal(new ScheduleDescription("詳細"), viewModel.BuildDescription());
    }
}
