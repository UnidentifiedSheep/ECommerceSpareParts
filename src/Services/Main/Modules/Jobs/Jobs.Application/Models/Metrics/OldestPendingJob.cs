namespace Main.Modules.Jobs.Application.Models.Metrics;

public sealed record OldestPendingJob(string SystemName, DateTime CreatedAt);
