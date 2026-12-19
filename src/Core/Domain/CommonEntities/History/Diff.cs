namespace Domain.CommonEntities.History;

public sealed record Diff<T>(T Prev, T New);
