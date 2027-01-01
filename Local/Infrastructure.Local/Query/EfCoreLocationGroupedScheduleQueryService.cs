using Application;
using Domain;
using static Infrastructure.ScheduleRecordReader;

namespace Infrastructure;

public sealed class EfCoreLocationGroupedScheduleQueryService(ILocalDbContext dbContext) : ILocationGroupedScheduleQueryService
{
    public async Task<LocationGroupedSchedules> GetAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var rows = await ListWithLocationAsync(dbContext, dbContext.ScheduleRecords, period, cancellationToken);

        var (_, registered) = Assemble(rows.Where(row => row.Location is not null));
        var (noLocation, unregistered) = Assemble(rows.Where(row => row.Location is null));

        return new LocationGroupedSchedules(
            noLocation, unregistered, new RegisteredLocationScheduleOutlines(registered, ToCoordinates(rows)));
    }

    private static (ScheduleOutlines? NoLocationSchedules, LocationGroupedScheduleOutlines LocatedSchedules) Assemble(
        IEnumerable<ScheduleWithLocation> rows)
        => ScheduleOutlineAssembler.Assemble(rows
            .Select(row => row.Schedule)
            .Select(r => new ScheduleReadModel(new ScheduleId(r.Id), ToTitle(r), ToPeriod(r), ToLocation(r), ToWarningConditions(r)))
            .ToList());
}
