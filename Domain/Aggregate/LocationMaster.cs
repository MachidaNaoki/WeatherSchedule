namespace Domain;

public sealed class LocationMaster
{
    public LocationMasterIdentity Identity { get; }
    public GeoCoordinate Coordinate { get; private set; }
    public bool IsDeleted { get; private set; }

    internal LocationMaster(LocationName name, GeoCoordinate coordinate)
    {
        Identity = new LocationMasterIdentity(name);
        Coordinate = coordinate;
    }

    private LocationMaster(LocationMasterIdentity identity, GeoCoordinate coordinate)
    {
        Identity = identity;
        Coordinate = coordinate;
    }

    public static LocationMaster Load(LocationMasterIdentity identity, GeoCoordinate coordinate)
    {
        return new LocationMaster(identity, coordinate);
    }

    public void Delete()
    {
        IsDeleted = true;
    }

    public void Update(GeoCoordinate coordinate)
    {
        Coordinate = coordinate;
    }
}
