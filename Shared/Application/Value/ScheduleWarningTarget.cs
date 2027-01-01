using Domain;

namespace Application;

// 場所と警告条件の両方がある予定(バッチの警告判定の対象)。場所はLocationGroupedScheduleWarningTargetsのキーで持つ
public sealed record ScheduleWarningTarget(ScheduleTitle? Title, SchedulePeriod Period, DateWarningConditions WarningConditions);
