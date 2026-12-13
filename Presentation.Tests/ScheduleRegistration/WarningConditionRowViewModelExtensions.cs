using Domain;
using Presentation;

namespace Presentation.Tests;

internal static class WarningConditionRowViewModelExtensions
{
    public static WeatherConditionCheckViewModel WeatherCheck(this WarningConditionRowViewModel row, WeatherCondition weather)
        => row.WeatherChecks.Single(check => check.Weather == weather);
}
