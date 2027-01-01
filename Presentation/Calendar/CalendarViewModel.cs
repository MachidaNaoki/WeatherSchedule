using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;

namespace Presentation;

public partial class CalendarViewModel : ObservableObject
{
    private readonly IScopeFactory<IGetSchedulesGroupedByLocationUseCase> getSchedulesUseCaseScopeFactory;
    private readonly IScopeFactory<ILogoutUseCase> logoutUseCaseScopeFactory;
    private CancellationTokenSource? scheduleRefreshCancellation;

    public ColumnHeaderViewModel ColumnHeader { get; }

    public RowHeightViewModel RegisteredGroupsHeightBoundary { get; } = new() { Height = 300 };

    [ObservableProperty]
    private IReadOnlyList<RegisteredLocationGroupViewModel> registeredLocationGroups = Array.Empty<RegisteredLocationGroupViewModel>();

    [ObservableProperty]
    private IReadOnlyList<UnregisteredLocationGroupViewModel> unregisteredLocationGroups = Array.Empty<UnregisteredLocationGroupViewModel>();

    public event EventHandler<ScheduleEditRequest>? ScheduleEditRequested;

    public event EventHandler? OpenLocationMasterRequested;

    public event EventHandler? OpenScheduleRegistrationRequested;

    public event EventHandler? LogoutConfirmationRequested;

    private CalendarViewModel(IScopeFactory<IGetSchedulesGroupedByLocationUseCase> getSchedulesUseCaseScopeFactory, IScopeFactory<ILogoutUseCase> logoutUseCaseScopeFactory, ColumnHeaderViewModel columnHeader)
    {
        this.getSchedulesUseCaseScopeFactory = getSchedulesUseCaseScopeFactory;
        this.logoutUseCaseScopeFactory = logoutUseCaseScopeFactory;
        ColumnHeader = columnHeader;
        ColumnHeader.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(ColumnHeaderViewModel.FirstDay))
            {
                await RefreshAsync();
            }
        };
    }

    public static async Task<CalendarViewModel> CreateAsync(
        IScopeFactory<IGetSchedulesGroupedByLocationUseCase> getSchedulesUseCaseScopeFactory,
        IScopeFactory<ILogoutUseCase> logoutUseCaseScopeFactory,
        ColumnHeaderViewModel columnHeader)
    {
        var viewModel = new CalendarViewModel(getSchedulesUseCaseScopeFactory, logoutUseCaseScopeFactory, columnHeader);
        await viewModel.LoadAndBindAsync();
        return viewModel;
    }

    private async Task RefreshAsync()
    {
        try
        {
            await LoadAndBindAsync();
        }
        // 新しい取得を始めるときに自分で前回分を取り消した結果なので、失敗ではない
        catch (OperationCanceledException)
        {
        }
    }

    private async Task LoadAndBindAsync()
    {
        // 前回分が実行中でも、ここで必ずキャンセルしてから新しいリクエストを開始する。
        // 完了順が入れ替わっても古い結果で予定の表示が上書きされないようにするため。
        scheduleRefreshCancellation?.Cancel();
        scheduleRefreshCancellation?.Dispose();
        var cancellation = new CancellationTokenSource();
        scheduleRefreshCancellation = cancellation;

        RegisteredLocationGroups = Array.Empty<RegisteredLocationGroupViewModel>();
        UnregisteredLocationGroups = Array.Empty<UnregisteredLocationGroupViewModel>();
        var start = ColumnHeader.FirstDay.ToDateTime(TimeOnly.MinValue);
        var end = ColumnHeader.FirstDay.AddDays(ColumnHeader.DisplayDayCount).ToDateTime(TimeOnly.MinValue);
        var period = new ScheduleRetrievalPeriod(start, end);
        await using var scope = getSchedulesUseCaseScopeFactory.Create();
        var result = await scope.Instance.ExecuteAsync(period, cancellation.Token);

        RegisteredLocationGroups = result.RegisteredLocationGroups
            .Select(group => new RegisteredLocationGroupViewModel(group, ColumnHeader, RaiseScheduleEditRequestedAsync))
            .ToList();
        UnregisteredLocationGroups = result.UnregisteredLocationGroups
            .Select(group => new UnregisteredLocationGroupViewModel(group, ColumnHeader, RaiseScheduleEditRequestedAsync))
            .ToList();
    }

    private Task RaiseScheduleEditRequestedAsync(ScheduleId scheduleId)
    {
        ScheduleEditRequested?.Invoke(this, new ScheduleEditRequest(scheduleId));
        return Task.CompletedTask;
    }

    public Task ScheduleEditWindowClosedAsync() => RefreshAsync();

    public Task ScheduleRegistrationWindowClosedAsync() => RefreshAsync();

    public Task LocationMasterWindowClosedAsync() => RefreshAsync();

    [RelayCommand]
    private Task ReloadMenuItemClicked() => RefreshAsync();

    [RelayCommand]
    private void LocationMasterMenuItemClicked()
    {
        OpenLocationMasterRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ScheduleRegistrationMenuItemClicked()
    {
        OpenScheduleRegistrationRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void LogoutMenuItemClicked()
    {
        LogoutConfirmationRequested?.Invoke(this, EventArgs.Empty);
    }

    public async Task LogoutAsync()
    {
        await using var scope = logoutUseCaseScopeFactory.Create();
        await scope.Instance.ExecuteAsync();
    }
}
