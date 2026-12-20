namespace Main.Modules.History.Abstractions.Models;

public sealed record Diff<T>(T Prev, T New);
