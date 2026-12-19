using System.Text.Json;
using Application.Common.Interfaces.History;
using Application.Common.Models.History;
using Domain.CommonEntities.History;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Locan.Core.LocalizableMessages;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Common.Services.History;

public sealed class HistoryActivityRenderer(
	IEnumerable<HistoryReason> reasons,
	IServiceScopeFactory scopeFactory,
	IContextualLocalizer localizer) : IHistoryActivityRenderer
{
	private const string EmptyValue = "—";

	private readonly IReadOnlyDictionary<string, HistoryReason> _reasons = reasons
		.GroupBy(reason => reason.Code)
		.ToDictionary(group => group.Key, group => group.First());

	public async Task<IReadOnlyList<HistoryActivityDto>> RenderAsync(
		IReadOnlyList<HistoryActivityDto> activities,
		CancellationToken cancellationToken = default)
	{
		var names = await ResolveReferencesAsync(activities, cancellationToken);

		return activities.Select(activity => activity with { Text = Render(activity.Reason, names) }).ToArray();
	}

	private string Render(
		EntityHistoryReason reason,
		IReadOnlyDictionary<EntityHistoryReference, string> names)
	{
		if (!_reasons.TryGetValue(reason.Code, out var definition))
			return reason.Code;

		ILocalizableMessage message = new LocalizableMessage(
			definition.Name.MessageKey,
			reason.Values.Count + reason.References.Count);

		foreach (var (name, value) in reason.Values)
			message = message.WithValue(name, FormatValue(value), null!);

		foreach (var (name, reference) in reason.References)
			message = message.WithValue(name, names.GetValueOrDefault(reference) ?? FallbackName(reference), null!);

		return localizer.TryGet(message, out var text) ? text : reason.Code;
	}

	private async Task<IReadOnlyDictionary<EntityHistoryReference, string>> ResolveReferencesAsync(
		IReadOnlyList<HistoryActivityDto> activities,
		CancellationToken cancellationToken)
	{
		var lookups = activities
			.SelectMany(activity => activity.Reason.References.Values)
			.Distinct()
			.GroupBy(reference => reference.Type)
			.Select(group => ResolveTypeAsync(group.Key, group.ToArray(), cancellationToken));

		var resolved = await Task.WhenAll(lookups);
		return resolved.SelectMany(names => names).ToDictionary(pair => pair.Key, pair => pair.Value);
	}

	private async Task<IReadOnlyDictionary<EntityHistoryReference, string>> ResolveTypeAsync(
		string type,
		IReadOnlyList<EntityHistoryReference> references,
		CancellationToken cancellationToken)
	{
		await using var scope = scopeFactory.CreateAsyncScope();
		var resolver = scope.ServiceProvider
			.GetServices<IHistoryReferenceResolver>()
			.FirstOrDefault(item => item.Type == type);
		if (resolver is null)
			return new Dictionary<EntityHistoryReference, string>();

		var names = await resolver.ResolveAsync(
			references.Select(reference => reference.Key).ToArray(),
			cancellationToken);

		return references
			.Where(reference => names.ContainsKey(reference.Key))
			.ToDictionary(reference => reference, reference => names[reference.Key]);
	}

	private static object FormatValue(object? value)
		=> value switch
		{
			null => EmptyValue,
			JsonElement { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined } => EmptyValue,
			JsonElement { ValueKind: JsonValueKind.Number } element => element.GetDecimal(),
			JsonElement { ValueKind: JsonValueKind.String } element => element.GetString() ?? EmptyValue,
			JsonElement element => element.GetRawText(),
			_ => value
		};

	private static string FallbackName(EntityHistoryReference reference)
	{
		var values = JsonSerializer.Deserialize<JsonElement[]>(reference.Key) ?? [];
		return "#" + string.Join(", ", values.Select(value => value.ValueKind == JsonValueKind.String
			? value.GetString()
			: value.GetRawText()));
	}
}
