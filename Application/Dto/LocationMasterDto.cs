using Domain;

namespace Application;

public sealed record LocationMasterDto(LocationMasterIdentity Identity, GeoCoordinate Coordinate);
