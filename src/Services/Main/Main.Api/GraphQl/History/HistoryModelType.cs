using System.Reflection;
using HotChocolate.Language;
using HotChocolate.Types;
using Main.Api.GraphQl.References;
using Main.Modules.History.Abstractions.Models;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Api.GraphQl.History;

internal sealed class HistoryModelType<T> : ObjectType<T>
	where T : class
{
	protected override void Configure(IObjectTypeDescriptor<T> descriptor)
	{
		foreach (var link in HistorySchema.Links(typeof(T)))
			if (HistorySchema.IsDiff(link.Property.PropertyType))
				AddDiffLink(descriptor, link);
			else
				AddLink(descriptor, link);
	}

	private static void AddLink(IObjectTypeDescriptor<T> descriptor, HistoryLink link)
		=> descriptor.Field(HistorySchema.RefName(link.Property))
			.Type(new NamedTypeNode(GqlReferenceFactory.TypeName(link.Entity)))
			.Resolve(context => GqlReferenceFactory.CreateAsync(
				link.Entity,
				link.Property.GetValue(context.Parent<T>()),
				context.Services,
				context.RequestAborted));

	private static void AddDiffLink(IObjectTypeDescriptor<T> descriptor, HistoryLink link)
	{
		var prev = link.Property.PropertyType.GetProperty(nameof(Diff<int>.Prev))!;
		var next = link.Property.PropertyType.GetProperty(nameof(Diff<int>.New))!;
		descriptor.Field(HistorySchema.RefName(link.Property))
			.Type(new NamedTypeNode(HistorySchema.RefDiffName(link.Entity)))
			.Resolve(async context =>
			{
				var diff = link.Property.GetValue(context.Parent<T>());
				if (diff is null)
					return null;

				return new HistoryRefDiff(
					await GqlReferenceFactory.CreateAsync(link.Entity, prev.GetValue(diff), context.Services, context.RequestAborted),
					await GqlReferenceFactory.CreateAsync(link.Entity, next.GetValue(diff), context.Services, context.RequestAborted));
			});
	}
}

internal sealed record HistoryLink(PropertyInfo Property, SchemaEntity Entity);
