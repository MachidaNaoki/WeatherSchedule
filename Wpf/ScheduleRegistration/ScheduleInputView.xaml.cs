using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Presentation;

namespace Wpf.Views;

public partial class ScheduleInputView : UserControl
{
    public ScheduleInputView(
        ScheduleTitleDescriptionInputViewModel titleDescription,
        SchedulePeriodInputViewModel period,
        ScheduleLocationInputViewModel location,
        ScheduleWeatherDisplayViewModel weather,
        WarningConditionTableViewModel warningConditions)
    {
        InitializeComponent();

        TitleSection.DataContext = titleDescription;
        DescriptionSection.DataContext = titleDescription;
        PeriodSection.DataContext = period;
        LocationSection.DataContext = location;
        WeatherSection.DataContext = weather;
        WarningSection.DataContext = warningConditions;

        StartDatePicker.SelectedDateChanged += RevertIfDateCleared;
        EndDatePicker.SelectedDateChanged += RevertIfDateCleared;
        weather.PropertyChanged += OnWeatherPropertyChanged;
    }

    private static void RevertIfDateCleared(object? sender, SelectionChangedEventArgs e)
    {
        var datePicker = (DatePicker)sender!;
        if (datePicker.SelectedDate is null)
        {
            BindingOperations.GetBindingExpression(datePicker, DatePicker.SelectedDateProperty)?.UpdateTarget();
        }
    }

    private void OnWeatherPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ScheduleWeatherDisplayViewModel.Weathers))
        {
            WeatherScrollViewer.ScrollToLeftEnd();
        }
    }
}
