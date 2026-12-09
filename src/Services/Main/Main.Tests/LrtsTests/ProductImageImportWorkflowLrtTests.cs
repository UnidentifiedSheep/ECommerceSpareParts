using System.Text.Json;
using Application.Common.Interfaces.Lrt;
using Domain.CommonEntities.Job;
using FluentAssertions;
using Main.Modules.Product.Application.Lrts.ProductImageImport;
using Main.Modules.Product.Application.Lrts.ProductImageStorageSync;
using Microsoft.Extensions.DependencyInjection;
using Tests.TestContainers.Combined;

namespace Tests.LrtsTests;

public sealed class ProductImageImportWorkflowLrtTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	[Fact]
	public void CreatesImportStepFollowedBySynchronization()
	{
		var job = Scope.ServiceProvider.GetRequiredService<IJobCreationDispatcher>()
			.Create(
				ProductImageImportWorkflowLrt.Name,
				JsonSerializer.Serialize(new ProductImageImportInputState { FileName = "images.csv" }),
				3);

		var workflow = job.Should().BeOfType<MultiStepJob>().Subject;
		workflow.Steps.Select(step => step.SystemName)
			.Should()
			.Equal(ProductImageImportLrt.Name, ProductImageStorageSyncLrt.Name);
		var (import, sync) = (workflow.Steps[0], workflow.Steps[1]);
		workflow.Dependencies.Should()
			.ContainSingle(dependency => dependency.StepId == sync.Id && dependency.DependsOnStepId == import.Id);
	}
}
