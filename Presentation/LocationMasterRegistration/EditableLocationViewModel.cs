using CommunityToolkit.Mvvm.ComponentModel;
using Domain;

namespace Presentation;

public partial class EditableLocationViewModel : ObservableObject
{
    [ObservableProperty]
    private string locationName = string.Empty;

    public LocationNameResult BuildLocationName() => Domain.LocationName.Create(LocationName);
}
