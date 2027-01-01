using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LocationMasterListViewModelTests
{
    private static readonly LocationMasterDto Tokyo = new(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m));
    private static readonly LocationMasterDto Osaka = new(new LocationMasterIdentity(new LocationName("大阪"), 2), new GeoCoordinate(34.6864m, 135.5200m));
    private static readonly LocationMasterListItem TokyoItem = LocationMasterListItem.From(Tokyo);
    private static readonly LocationMasterListItem OsakaItem = LocationMasterListItem.From(Osaka);

    [Fact]
    public async Task 生成時の検索は検索UseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(""))
            .Callback(() => calls.Add("検索"))
            .ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var searchScopeMock = new Mock<IScope<SearchLocationMastersUseCase>>();
        searchScopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var searchScopeFactoryMock = TestScopeFactory.CreateMock(searchUseCase, searchScopeMock);

        await LocationMasterListViewModel.CreateAsync(searchScopeFactoryMock.Object, TestScopeFactory.Of(deleteUseCase));

        searchScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "検索", "破棄" }, calls);
    }

    [Fact]
    public async Task 検索ボタンをクリックするたびに検索UseCaseのScopeを作り実行後に破棄する()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var searchScopeMock = new Mock<IScope<SearchLocationMastersUseCase>>();
        var searchScopeFactoryMock = TestScopeFactory.CreateMock(searchUseCase, searchScopeMock);
        var viewModel = await LocationMasterListViewModel.CreateAsync(searchScopeFactoryMock.Object, TestScopeFactory.Of(deleteUseCase));

        await viewModel.SearchButtonClickedCommand.ExecuteAsync(null);

        searchScopeFactoryMock.Verify(f => f.Create(), Times.Exactly(2));
        searchScopeMock.Verify(s => s.DisposeAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task 削除に成功すると削除UseCaseのScopeを1つ作り破棄する()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<LocationMasterIdentity>()))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var deleteScopeMock = new Mock<IScope<DeleteLocationMasterUseCase>>();
        var deleteScopeFactoryMock = TestScopeFactory.CreateMock(new DeleteLocationMasterUseCase(repositoryMock.Object), deleteScopeMock);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), deleteScopeFactoryMock.Object);

        await viewModel.DeleteAsync(new LocationMasterIdentity(new LocationName("東京"), 1));

        deleteScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        deleteScopeMock.Verify(s => s.DisposeAsync(), Times.Once());
    }

    [Fact]
    public async Task 削除UseCaseが失敗しても削除UseCaseのScopeは破棄される()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(It.IsAny<LocationMasterIdentity>()))
            .ReturnsAsync((LocationMasterLoadResult)new LocationMasterLoadChangedByOthers());
        var deleteUseCase = new DeleteLocationMasterUseCase(repositoryMock.Object);
        var deleteScopeMock = new Mock<IScope<DeleteLocationMasterUseCase>>();
        var deleteScopeFactoryMock = TestScopeFactory.CreateMock(deleteUseCase, deleteScopeMock);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), deleteScopeFactoryMock.Object);

        await viewModel.DeleteAsync(new LocationMasterIdentity(new LocationName("東京"), 1));

        deleteScopeFactoryMock.Verify(f => f.Create(), Times.Once());
        deleteScopeMock.Verify(s => s.DisposeAsync(), Times.Once());
    }

    [Fact]
    public async Task 生成時に空キーワードで検索し一覧を保持する()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo, Osaka });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);

        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));

        Assert.Equal(new List<LocationMasterListItem> { TokyoItem, OsakaItem }, viewModel.LocationMasters);
    }

    [Fact]
    public async Task 検索ボタンをクリックして検索に失敗した場合一覧と選択がクリアされる()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("大阪")).ThrowsAsync(new InvalidOperationException("検索に失敗しました。", new Exception()));
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "大阪";
        viewModel.SelectedLocationMaster = TokyoItem;

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.SearchButtonClickedCommand.ExecuteAsync(null));

        Assert.Empty(viewModel.LocationMasters);
        Assert.Null(viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task 検索ボタンをクリックするとSearchKeywordで再検索される()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto>());
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("東")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "東";

        await viewModel.SearchButtonClickedCommand.ExecuteAsync(null);

        Assert.Equal(new List<LocationMasterListItem> { TokyoItem }, viewModel.LocationMasters);
    }

    [Fact]
    public async Task 検索ボタンをクリックすると選択中の位置情報がクリアされる()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SelectedLocationMaster = TokyoItem;

        await viewModel.SearchButtonClickedCommand.ExecuteAsync(null);

        Assert.Null(viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task 追加ボタンをクリックするとOpenLocationMasterRegistrationRequestedイベントが発火する()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        var raised = false;
        viewModel.OpenLocationMasterRegistrationRequested += (_, _) => raised = true;

        viewModel.AddButtonClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task 削除ボタンをクリックすると選択中の項目VMから取り出したIdentityでDeleteConfirmationRequestedイベントが発火する()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SelectedLocationMaster = TokyoItem;
        LocationMasterIdentity? requestedIdentity = null;
        viewModel.DeleteConfirmationRequested += (_, identity) => requestedIdentity = identity;

        viewModel.DeleteButtonClickedCommand.Execute(null);

        Assert.Equal(new LocationMasterIdentity(new LocationName("東京"), 1), requestedIdentity);
    }

    [Fact]
    public async Task 選択中の場所名が無い場合は削除ボタンをクリックしてもDeleteConfirmationRequestedイベントが発火しない()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        var raised = false;
        viewModel.DeleteConfirmationRequested += (_, _) => raised = true;

        viewModel.DeleteButtonClickedCommand.Execute(null);

        Assert.False(raised);
    }

    [Fact]
    public async Task DeleteAsyncにVOを渡すと削除UseCaseへ渡りキーワードを保持したまま再検索され選択がクリアされる()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("東")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(new LocationMasterIdentity(new LocationName("東京"), 1)))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var deleteUseCase = new DeleteLocationMasterUseCase(repositoryMock.Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "東";
        viewModel.SelectedLocationMaster = TokyoItem;

        await viewModel.DeleteAsync(new LocationMasterIdentity(new LocationName("東京"), 1));

        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<LocationMaster>(m => m.Identity.Name == new LocationName("東京") && m.IsDeleted)),
            Times.Once());
        Assert.Equal(new List<LocationMasterListItem> { TokyoItem }, viewModel.LocationMasters);
        Assert.Null(viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task DeleteAsync後の再検索に失敗した場合一覧が空になる()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("東"))
            .ThrowsAsync(new InvalidOperationException("検索に失敗しました。", new Exception()));
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(new LocationMasterIdentity(new LocationName("東京"), 1)))
            .ReturnsAsync((LocationMasterLoadResult)LocationMaster.Load(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m)));
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<LocationMaster>()))
            .ReturnsAsync((LocationMasterSaveResult)new LocationMasterSaveSucceeded());
        var deleteUseCase = new DeleteLocationMasterUseCase(repositoryMock.Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "東";

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.DeleteAsync(new LocationMasterIdentity(new LocationName("東京"), 1)));

        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<LocationMaster>(m => m.Identity.Name == new LocationName("東京") && m.IsDeleted)),
            Times.Once());
        Assert.Empty(viewModel.LocationMasters);
        Assert.Null(viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task 他で変更されているとメッセージでErrorOccurredイベントが発火し一覧は変化しない()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var repositoryMock = new Mock<ILocationMasterRepository>();
        repositoryMock.Setup(r => r.LoadAsync(new LocationMasterIdentity(new LocationName("東京"), 1)))
            .ReturnsAsync((LocationMasterLoadResult)new LocationMasterLoadChangedByOthers());
        var deleteUseCase = new DeleteLocationMasterUseCase(repositoryMock.Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        string? errorMessage = null;
        viewModel.ErrorOccurred += (_, message) => errorMessage = message;

        await viewModel.DeleteAsync(new LocationMasterIdentity(new LocationName("東京"), 1));

        Assert.Equal("場所情報が他で変更されているため削除できませんでした。最新の情報を取得し直してください。", errorMessage);
        Assert.Equal(new List<LocationMasterListItem> { TokyoItem }, viewModel.LocationMasters);
        queryRepositoryMock.Verify(r => r.SearchByNameAsync(It.IsAny<string>()), Times.Once());
    }

    [Fact]
    public async Task 更新ボタンをクリックすると選択中の場所情報でOpenLocationMasterUpdateRequestedイベントが発火する()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SelectedLocationMaster = TokyoItem;
        LocationMasterUpdateRequest? requested = null;
        viewModel.OpenLocationMasterUpdateRequested += (_, request) => requested = request;

        viewModel.UpdateButtonClickedCommand.Execute(null);

        Assert.Equal(new LocationMasterUpdateRequest(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35.681236m, 139.767125m)), requested);
    }

    [Fact]
    public async Task 選択中の場所名が無い場合は更新ボタンをクリックしてもOpenLocationMasterUpdateRequestedイベントが発火しない()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync(It.IsAny<string>())).ReturnsAsync(new List<LocationMasterDto>());
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        var raised = false;
        viewModel.OpenLocationMasterUpdateRequested += (_, _) => raised = true;

        viewModel.UpdateButtonClickedCommand.Execute(null);

        Assert.False(raised);
    }

    [Fact]
    public async Task RefreshAfterUpdateAsyncを呼ぶとキーワードを保持したまま再検索結果の中の場所が選択される()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto>());
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("東")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "東";

        await viewModel.RefreshAfterUpdateAsync(new LocationName("東京"));

        Assert.Equal("東", viewModel.SearchKeyword);
        Assert.Equal(new List<LocationMasterListItem> { TokyoItem }, viewModel.LocationMasters);
        Assert.Equal(TokyoItem, viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task RefreshAfterUpdateAsyncで再検索に失敗した場合一覧が空になり選択されない()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo });
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("東"))
            .ThrowsAsync(new InvalidOperationException("検索に失敗しました。", new Exception()));
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "東";

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.RefreshAfterUpdateAsync(new LocationName("東京")));

        Assert.Empty(viewModel.LocationMasters);
        Assert.Null(viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task RefreshAfterRegistrationAsyncを呼ぶとキーワードがクリアされ再検索結果の中の場所が選択される()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.Setup(r => r.SearchByNameAsync("")).ReturnsAsync(new List<LocationMasterDto> { Tokyo, Osaka });
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));
        viewModel.SearchKeyword = "大阪";

        await viewModel.RefreshAfterRegistrationAsync(new LocationName("東京"));

        Assert.Equal(string.Empty, viewModel.SearchKeyword);
        Assert.Equal(new List<LocationMasterListItem> { TokyoItem, OsakaItem }, viewModel.LocationMasters);
        Assert.Equal(TokyoItem, viewModel.SelectedLocationMaster);
    }

    [Fact]
    public async Task RefreshAfterRegistrationAsyncで再検索に失敗した場合一覧が空になり選択されない()
    {
        var queryRepositoryMock = new Mock<ILocationMasterQueryRepository>();
        queryRepositoryMock.SetupSequence(r => r.SearchByNameAsync(""))
            .ReturnsAsync(new List<LocationMasterDto> { Tokyo })
            .ThrowsAsync(new InvalidOperationException("検索に失敗しました。", new Exception()));
        var searchUseCase = new SearchLocationMastersUseCase(queryRepositoryMock.Object);
        var deleteUseCase = new DeleteLocationMasterUseCase(new Mock<ILocationMasterRepository>().Object);
        var viewModel = await LocationMasterListViewModel.CreateAsync(TestScopeFactory.Of(searchUseCase), TestScopeFactory.Of(deleteUseCase));

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.RefreshAfterRegistrationAsync(new LocationName("東京")));

        Assert.Empty(viewModel.LocationMasters);
        Assert.Null(viewModel.SelectedLocationMaster);
    }
}
