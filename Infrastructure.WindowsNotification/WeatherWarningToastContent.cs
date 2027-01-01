namespace Infrastructure;

// トースト1つ分の文面
public sealed record WeatherWarningToastContent(string Title, string Schedule, string Reason);
