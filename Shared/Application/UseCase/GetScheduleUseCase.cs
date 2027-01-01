using Domain;

namespace Application;

public interface IGetScheduleUseCase
{
    Task<GetScheduleResult> ExecuteAsync(ScheduleId id);
}

public sealed class GetScheduleUseCase(IScheduleDetailQueryRepository queryRepository) : IGetScheduleUseCase
{
    public async Task<GetScheduleResult> ExecuteAsync(ScheduleId id)
        => (await queryRepository.GetAsync(id)) switch
        {
            ScheduleDetailDto detail => detail,
            ScheduleDetailQueryNotFound => new GetScheduleNotFound(),
        };
}

public sealed record GetScheduleNotFound;

public union GetScheduleResult(ScheduleDetailDto, GetScheduleNotFound);
