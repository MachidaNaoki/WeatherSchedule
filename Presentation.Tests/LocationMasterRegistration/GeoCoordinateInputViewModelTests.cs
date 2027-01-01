using System.Globalization;
using Domain;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class GeoCoordinateInputViewModelTests
{
    [Fact]
    public void 初期値はLatitudeとLongitudeがnullでCoordinateTextはコンマのみになる()
    {
        var viewModel = CreateViewModel();

        Assert.Null(viewModel.Latitude);
        Assert.Null(viewModel.Longitude);
        Assert.Equal(", ", viewModel.CoordinateText);
    }

    [Fact]
    public void 緯度経度を渡して生成するとLatitudeとLongitudeに初期値が設定される()
    {
        var viewModel = new GeoCoordinateInputViewModel(35.681236m, 139.767125m);

        Assert.Equal(35.681236m, viewModel.Latitude);
        Assert.Equal(139.767125m, viewModel.Longitude);
    }

    [Fact]
    public void 正しいフォーマットを設定するとLatitudeとLongitudeが更新される()
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        Assert.Equal(35.681236m, viewModel.Latitude);
        Assert.Equal(139.767125m, viewModel.Longitude);
    }

    [Theory]
    [InlineData(" , 139.767125", "", "139.767125")]
    [InlineData("35.681236, ", "35.681236", "")]
    public void 片側のみ空白にするとその値だけnullに戻る(string input, string expectedLatitude, string expectedLongitude)
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        viewModel.CoordinateText = input;

        Assert.Equal(ParseOrNull(expectedLatitude), viewModel.Latitude);
        Assert.Equal(ParseOrNull(expectedLongitude), viewModel.Longitude);
    }

    [Fact]
    public void 両方空白にするとLatitudeとLongitudeがともにnullに戻る()
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        viewModel.CoordinateText = " , ";

        Assert.Null(viewModel.Latitude);
        Assert.Null(viewModel.Longitude);
    }

    [Fact]
    public void カンマ無しで数値のみ入力すると緯度だけ更新され経度はnullに戻る()
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        viewModel.CoordinateText = "40.123456";

        Assert.Equal(40.123456m, viewModel.Latitude);
        Assert.Null(viewModel.Longitude);
    }

    [Theory]
    [InlineData("35.1234565, 139.1234565", "35.123457", "139.123457")]
    [InlineData("-35.1234565, -139.1234565", "-35.123457", "-139.123457")] // 境界値: 負の値は0から離れる方向に四捨五入される
    public void 確定時に小数点以下7桁目が四捨五入される(string input, string expectedLatitude, string expectedLongitude)
    {
        var viewModel = CreateViewModel();

        viewModel.CoordinateText = input;

        Assert.Equal(ParseOrNull(expectedLatitude), viewModel.Latitude);
        Assert.Equal(ParseOrNull(expectedLongitude), viewModel.Longitude);
    }

    [Fact]
    public void カンマ無し単体入力でも確定時に四捨五入される()
    {
        var viewModel = CreateViewModel("35.1234565");

        Assert.Equal(35.123457m, viewModel.Latitude);
        Assert.Null(viewModel.Longitude);
    }

    [Theory]
    [InlineData("不正な値")] // 不正なフォーマット: カンマが無く数値でもない
    [InlineData("91, 139.767125")] // 範囲外: 緯度が90を超える
    [InlineData("35.681236, 181")] // 範囲外: 経度が180を超える
    [InlineData("91")] // 範囲外: カンマ無しの緯度単体入力
    public void 不正な入力を設定すると値は変わらない(string input)
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        viewModel.CoordinateText = input;

        Assert.Equal(35.681236m, viewModel.Latitude);
        Assert.Equal(139.767125m, viewModel.Longitude);
    }

    [Theory]
    [InlineData("不正な値")] // 不正なフォーマット: カンマが無く数値でもない
    [InlineData("1, 2, 3")] // 不正なフォーマット: カンマの数が不正
    public void フォーマット不正時にValidationFailedがフォーマットエラーメッセージで発火する(string input)
    {
        var viewModel = CreateViewModel();
        string? message = null;
        viewModel.ValidationFailed += (_, m) => message = m;

        viewModel.CoordinateText = input;

        Assert.Equal("緯度, 経度の形式で入力してください。", message);
    }

    [Theory]
    [InlineData("91, 139.767125")] // 範囲外: 緯度が90を超える
    [InlineData("35.681236, 181")] // 範囲外: 経度が180を超える
    [InlineData("91")] // 範囲外: カンマ無しの緯度単体入力
    public void 範囲外入力時にValidationFailedが範囲エラーメッセージで発火する(string input)
    {
        var viewModel = CreateViewModel();
        string? message = null;
        viewModel.ValidationFailed += (_, m) => message = m;

        viewModel.CoordinateText = input;

        Assert.Equal($"緯度は{Latitude.MinimumValue}~{Latitude.MaximumValue}、経度は{Longitude.MinimumValue}~{Longitude.MaximumValue}の範囲で入力してください。", message);
    }

    [Fact]
    public void 正常な入力ではValidationFailedが発火しない()
    {
        var viewModel = CreateViewModel();
        var raised = false;
        viewModel.ValidationFailed += (_, _) => raised = true;

        viewModel.CoordinateText = "35.681236, 139.767125";
        viewModel.CoordinateText = " , ";
        viewModel.CoordinateText = "40.123456";

        Assert.False(raised);
    }

    [Fact]
    public void 不正なフォーマットを設定するとCoordinateTextは元の表示に戻る()
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        viewModel.CoordinateText = "不正な値";

        Assert.Equal("35.681236, 139.767125", viewModel.CoordinateText);
    }

    [Fact]
    public void 緯度経度が揃っていればBuildCoordinateは成功し座標を返す()
    {
        var viewModel = CreateViewModel("35.681236, 139.767125");

        var result = viewModel.BuildCoordinate();

        Assert.Equal(new GeoCoordinate(35.681236m, 139.767125m), Assert.IsType<GeoCoordinate>(result.Value));
    }

    [Theory]
    [InlineData(null)] // 両方未入力
    [InlineData("35.681236")] // 経度だけ未入力
    [InlineData(" , 139.767125")] // 緯度だけ未入力
    public void 緯度経度のどちらかが未入力ならBuildCoordinateはMissingで失敗する(string? coordinateText)
    {
        var viewModel = CreateViewModel(coordinateText);

        var result = viewModel.BuildCoordinate();

        Assert.True(result is GeoCoordinateInputMissing);
    }

    private static GeoCoordinateInputViewModel CreateViewModel(string? initialCoordinateText = null)
    {
        var viewModel = new GeoCoordinateInputViewModel();
        if (initialCoordinateText is not null)
        {
            viewModel.CoordinateText = initialCoordinateText;
        }

        return viewModel;
    }

    private static decimal? ParseOrNull(string text) =>
        text.Length == 0 ? null : decimal.Parse(text, CultureInfo.InvariantCulture);
}
