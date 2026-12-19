using System.Text.Json;
using Main.Modules.History.Abstractions.Interfaces;

namespace Main.Modules.History.Abstractions.Models;

public sealed record UnknownHistoryModel(JsonElement Raw) : IHistoryModel;
