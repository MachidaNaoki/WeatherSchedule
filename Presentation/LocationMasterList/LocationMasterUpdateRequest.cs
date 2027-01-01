using Domain;

namespace Presentation;

public sealed record LocationMasterUpdateRequest(LocationMasterIdentity Identity, GeoCoordinate Coordinate);
