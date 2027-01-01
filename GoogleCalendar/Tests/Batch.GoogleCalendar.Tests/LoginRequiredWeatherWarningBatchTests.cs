using Application;
using Batch;
using Domain;
using Moq;

namespace Batch.Tests;

public class LoginRequiredWeatherWarningBatchTests
{
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 12, 1), new DateTime(2027, 1, 1));

    private readonly Mock<IGoogleAccountAuthenticator> _authenticatorMock = new();
    private readonly Mock<IScheduleWarningSourceQueryRepository> _scheduleSourceMock = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    // 対象の予定が無い状態にする。予定を取得した後の流れはWeatherWarningBatchTestsで確かめる
    public LoginRequiredWeatherWarningBatchTests()
    {
        _scheduleSourceMock.Setup(r => r.ListAsync(Period, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ScheduleWarningSource>());
    }

    private LoginRequiredWeatherWarningBatch CreateBatch()
        => new(
            new CheckLoginStatusUseCase(_authenticatorMock.Object),
            new WeatherWarningBatch(
                new GetWeatherWarningTargetsUseCase(
                    new WeatherWarningTargetQueryService(_scheduleSourceMock.Object, new Mock<IRegisteredLocationCoordinatesQueryRepository>().Object)),
                new NotifyWeatherWarningsUseCase(new Mock<IWeatherQueryRepository>().Object, new Mock<IWeatherWarningNotifier>().Object),
                _output),
            _output,
            _error);

    private static string Lines(params string[] lines) => string.Concat(lines.Select(line => line + Environment.NewLine));

    [Fact]
    public async Task ログイン済みの場合はログインの確認に続けて予定を取得し完了を返す()
    {
        _authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginStatus)new LoggedIn());

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchCompleted>(result.Value);
        _scheduleSourceMock.Verify(r => r.ListAsync(Period, It.IsAny<CancellationToken>()), Times.Once());
        Assert.StartsWith(Lines("ログインを確認しています...", "予定を取得しています..."), _output.ToString());
        Assert.Empty(_error.ToString());
    }

    [Fact]
    public async Task 未ログインの場合は予定を取得せずエラー出力にログインを促す文を出して未ログインを返す()
    {
        _authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginStatus)new NotLoggedIn());

        var result = await CreateBatch().ExecuteAsync(Period);

        Assert.IsType<WeatherWarningBatchNotLoggedIn>(result.Value);
        _scheduleSourceMock.Verify(r => r.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>()), Times.Never());
        Assert.Equal(Lines("ログインしていません。WeatherScheduleを起動してログインしてください"), _error.ToString());
        Assert.Equal(Lines("ログインを確認しています..."), _output.ToString());
    }

    // 確認の通信を待っている間に、何をしているかが見えるようにする
    [Fact]
    public async Task ログインの確認を始める前に確認中であることが出力されている()
    {
        string? outputBeforeLoginCheck = null;
        _authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>()))
            .Callback(() => outputBeforeLoginCheck = _output.ToString())
            .ReturnsAsync((LoginStatus)new LoggedIn());

        await CreateBatch().ExecuteAsync(Period);

        Assert.Equal(Lines("ログインを確認しています..."), outputBeforeLoginCheck);
    }
}
