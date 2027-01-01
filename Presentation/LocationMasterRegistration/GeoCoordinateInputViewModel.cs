using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public partial class GeoCoordinateInputViewModel : ObservableObject
{
    private const string InvalidFormatMessage = "緯度, 経度の形式で入力してください。";
    private static readonly string OutOfRangeMessage = $"緯度は{Domain.Latitude.MinimumValue}~{Domain.Latitude.MaximumValue}、経度は{Domain.Longitude.MinimumValue}~{Domain.Longitude.MaximumValue}の範囲で入力してください。";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoordinateText))]
    private decimal? latitude;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoordinateText))]
    private decimal? longitude;

    public event EventHandler<string>? ValidationFailed;

    public GeoCoordinateInputViewModel()
    {
    }

    public GeoCoordinateInputViewModel(decimal latitude, decimal longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public GeoCoordinateInputResult BuildCoordinate()
    {
        if (Latitude is null || Longitude is null)
        {
            return new GeoCoordinateInputMissing();
        }

        return new GeoCoordinate(Latitude.Value, Longitude.Value);
    }

    public string CoordinateText
    {
        get => $"{FormatPart(Latitude)}, {FormatPart(Longitude)}";
        set
        {
            switch (ParseCoordinateText(value))
            {
                case ParsedCoordinate parsed:
                    Latitude = parsed.Latitude;
                    Longitude = parsed.Longitude;
                    break;
                case CoordinateInvalidFormat:
                    ValidationFailed?.Invoke(this, InvalidFormatMessage);
                    break;
                case CoordinateOutOfRange:
                    ValidationFailed?.Invoke(this, OutOfRangeMessage);
                    break;
            }

            OnPropertyChanged(nameof(CoordinateText));
        }
    }

    private static string FormatPart(decimal? value) => value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    private static CoordinateParseResult ParseCoordinateText(string text)
    {
        var parts = text.Split(',');
        if (parts.Length == 1)
        {
            return ParsePart(parts[0], CreateLatitudeValue) switch
            {
                ParsedPart { Value: null } => new CoordinateInvalidFormat(),
                ParsedPart latitude => new ParsedCoordinate(latitude.Value, null),
                CoordinateInvalidFormat invalidFormat => invalidFormat,
                CoordinateOutOfRange outOfRange => outOfRange,
            };
        }

        if (parts.Length != 2)
        {
            return new CoordinateInvalidFormat();
        }

        return ParsePart(parts[0], CreateLatitudeValue) switch
        {
            ParsedPart latitude => ParsePart(parts[1], CreateLongitudeValue) switch
            {
                ParsedPart longitude => new ParsedCoordinate(latitude.Value, longitude.Value),
                CoordinateInvalidFormat invalidFormat => invalidFormat,
                CoordinateOutOfRange outOfRange => outOfRange,
            },
            CoordinateInvalidFormat invalidFormat => invalidFormat,
            CoordinateOutOfRange outOfRange => outOfRange,
        };
    }

    private static PartParseResult ParsePart(string text, Func<decimal, PartParseResult> create)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return new ParsedPart(null);
        }

        if (!decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            return new CoordinateInvalidFormat();
        }

        return create(parsed);
    }

    private static PartParseResult CreateLatitudeValue(decimal value)
        => Domain.Latitude.Create(value) switch
        {
            Latitude validated => new ParsedPart(validated.Value),
            LatitudeOutOfRange => new CoordinateOutOfRange(),
        };

    private static PartParseResult CreateLongitudeValue(decimal value)
        => Domain.Longitude.Create(value) switch
        {
            Longitude validated => new ParsedPart(validated.Value),
            LongitudeOutOfRange => new CoordinateOutOfRange(),
        };

    private sealed record ParsedCoordinate(decimal? Latitude, decimal? Longitude);

    private sealed record ParsedPart(decimal? Value);

    private sealed record CoordinateInvalidFormat;

    private sealed record CoordinateOutOfRange;

    private union CoordinateParseResult(ParsedCoordinate, CoordinateInvalidFormat, CoordinateOutOfRange);

    private union PartParseResult(ParsedPart, CoordinateInvalidFormat, CoordinateOutOfRange);
}

public sealed record GeoCoordinateInputMissing;

public union GeoCoordinateInputResult(GeoCoordinate, GeoCoordinateInputMissing);
