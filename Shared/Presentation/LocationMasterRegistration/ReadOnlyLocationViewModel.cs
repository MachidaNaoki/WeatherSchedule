using Domain;

namespace Presentation;

public sealed class ReadOnlyLocationViewModel(LocationName locationName)
{
    public string LocationName { get; } = locationName.Value;
}
