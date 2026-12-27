using Enums;
using GraphQL.Common.Attributes;
using HotChocolate;
using Main.Api.GraphQl.Types.Inputs.Producer;
using Main.Api.GraphQl.Types.Producer;
using Main.Modules.Product.Application.Commands.ProducerAliases;
using Main.Modules.Product.Application.Commands.ProducerAliases.AddAlias;
using Main.Modules.Product.Application.Commands.ProducerSourceMappings;
using Main.Modules.Product.Application.Commands.ProducerSourceMappings.CreateProducerSourceMapping;
using Main.Modules.Product.Application.Commands.Producers;
using Main.Modules.Product.Application.Commands.Producers.CreateProducer;
using Main.Modules.Product.Application.Commands.Producers.EditProducer;
using MediatR;

namespace Main.Api.GraphQl.Mutations;

public sealed class ProducerMutations
{
	[GraphQLName("create")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_CREATE)]
	public async Task<GqlProducer> CreateAsync(
		GqlCreateProducerInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(new CreateProducerCommand(input.ToDto()), cancellationToken);
		return new GqlProducer(result.ProducerId);
	}

	[GraphQLName("edit")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_EDIT)]
	public async Task<GqlProducer> EditAsync(
		int producerId,
		GqlPatchProducerInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(new EditProducerCommand(producerId, input.ToDto()), cancellationToken);
		return new GqlProducer(result.ProducerId);
	}

	[GraphQLName("delete")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_DELETE)]
	public async Task<bool> DeleteAsync(
		int id,
		ISender sender,
		CancellationToken cancellationToken)
	{
		await sender.Send(new DeleteProducerCommand(id), cancellationToken);
		return true;
	}

	[GraphQLName("addAlias")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_EDIT)]
	public async Task<GqlProducer> AddAliasAsync(
		GqlProducerAliasInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		await sender.Send(new AddAliasCommand(input.ProducerId, input.Alias), cancellationToken);
		return new GqlProducer(input.ProducerId);
	}

	[GraphQLName("deleteAlias")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_EDIT)]
	public async Task<GqlProducer> DeleteAliasAsync(
		GqlProducerAliasInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		await sender.Send(new DeleteAliasCommand(input.ProducerId, input.Alias), cancellationToken);
		return new GqlProducer(input.ProducerId);
	}

	[GraphQLName("createSupplierMapping")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_EDIT)]
	public async Task<GqlProducerSourceMapping> CreateSourceMappingAsync(
		GqlCreateProducerSourceMappingInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new CreateProducerSourceMappingCommand(input.ToDto()),
			cancellationToken);
		return new GqlProducerSourceMapping(result.ProducerSourceMapping);
	}

	[GraphQLName("deleteSupplierMapping")]
	[RequireAllPermissions(PermissionCodes.PRODUCERS_EDIT)]
	public async Task<bool> DeleteSourceMappingAsync(
		int id,
		ISender sender,
		CancellationToken cancellationToken)
	{
		await sender.Send(new DeleteProducerSourceMappingCommand(id), cancellationToken);
		return true;
	}
}
