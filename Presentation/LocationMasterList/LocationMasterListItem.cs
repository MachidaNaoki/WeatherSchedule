using System.Globalization;
using Application;
using Domain;

namespace Presentation;

public sealed record LocationMasterListItem(LocationMasterIdentity Identity, GeoCoordinate Coordinate)
{
    public string Name => Identity.Name.Value;

    public string Latitude => Coordinate.Latitude.Value.ToString("F6", CultureInfo.InvariantCulture);

    public string Longitude => Coordinate.Longitude.Value.ToString("F6", CultureInfo.InvariantCulture);

    public static LocationMasterListItem From(LocationMasterDto dto) => new(dto.Identity, dto.Coordinate);
}
