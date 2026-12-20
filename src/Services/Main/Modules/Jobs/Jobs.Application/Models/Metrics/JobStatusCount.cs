using Domain.CommonEnums;

namespace Main.Modules.Jobs.Application.Models.Metrics;

public sealed record JobStatusCount(string SystemName, JobStatus Status, int Count);
