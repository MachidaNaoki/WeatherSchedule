namespace Domain;

public sealed record LocationMasterIdentity
{
    public LocationName Name { get; }
    public int? Version { get; }

    public LocationMasterIdentity(LocationName name, int version)
    {
        Name = name;
        Version = version;
    }

    internal LocationMasterIdentity(LocationName name)
    {
        Name = name;
    }
}
