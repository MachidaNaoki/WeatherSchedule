using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class WeatherConditionCheckViewModelTests
{
    [Fact]
    public void 集合に含まれる天気で生成するとIsCheckedはtrueになる()
    {
        var conditions = new HashSet<WeatherCondition> { WeatherCondition.Rain };

        var viewModel = new WeatherConditionCheckViewModel(WeatherCondition.Rain, conditions);

        Assert.True(viewModel.IsChecked);
    }

    [Fact]
    public void 集合に含まれない天気で生成するとIsCheckedはfalseになる()
    {
        var conditions = new HashSet<WeatherCondition> { WeatherCondition.Snow };

        var viewModel = new WeatherConditionCheckViewModel(WeatherCondition.Rain, conditions);

        Assert.False(viewModel.IsChecked);
    }

    [Fact]
    public void IsCheckedをtrueにすると天気が集合に追加される()
    {
        var conditions = new HashSet<WeatherCondition> { WeatherCondition.Snow };
        var viewModel = new WeatherConditionCheckViewModel(WeatherCondition.Rain, conditions);

        viewModel.IsChecked = true;

        Assert.True(viewModel.IsChecked);
        Assert.Equal(new HashSet<WeatherCondition> { WeatherCondition.Snow, WeatherCondition.Rain }, conditions);
    }

    [Fact]
    public void IsCheckedをfalseにすると天気が集合から除去される()
    {
        var conditions = new HashSet<WeatherCondition> { WeatherCondition.Rain, WeatherCondition.Snow };
        var viewModel = new WeatherConditionCheckViewModel(WeatherCondition.Rain, conditions);

        viewModel.IsChecked = false;

        Assert.False(viewModel.IsChecked);
        Assert.Equal(new HashSet<WeatherCondition> { WeatherCondition.Snow }, conditions);
    }

    [Fact]
    public void IsCheckedを変更するとIsCheckedのPropertyChangedが発火する()
    {
        var viewModel = new WeatherConditionCheckViewModel(WeatherCondition.Rain, new HashSet<WeatherCondition>());
        var raisedPropertyNames = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

        viewModel.IsChecked = true;

        Assert.Equal([nameof(WeatherConditionCheckViewModel.IsChecked)], raisedPropertyNames);
    }
}
