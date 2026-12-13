namespace Domain;

public sealed record GeoCoordinate
{
    public Latitude Latitude { get; }
    public Longitude Longitude { get; }

    public GeoCoordinate(Latitude latitude, Longitude longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public GeoCoordinate(decimal latitude, decimal longitude)
        : this(new Latitude(latitude), new Longitude(longitude))
    {
    }
}
