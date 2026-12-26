using Application.Common.Interfaces.Events;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Lrts.OffersRefresh;
using Tests.Stubs;

namespace Tests.LrtsTests;

public sealed class OffersRefreshLrtTests
{
	[Theory]
	[InlineData(null)]
	[InlineData("main")]
	public async Task DoWork_RefreshesImmediatelyInsteadOfEnqueuingItselfAgain(string? storageCode)
	{
		var sender = new Mock<ISender>();
		var services = new ServiceCollection().AddSingleton(sender.Object).BuildServiceProvider();
		var lrt = new ExposedLrt(
			new ApplicationTransactionFactoryStub(
				Mock.Of<IUnitOfWork>(),
				Mock.Of<IRepositoryProvider>(),
				Mock.Of<IIntegrationEventScope>(),
				services));

		await lrt.Run(new OffersRefreshState { ProductId = 7, StorageCode = storageCode });

		sender.Verify(
			x => x.Send(new RefreshOffersCommand(7, storageCode, false), It.IsAny<CancellationToken>()),
			Times.Once);
		sender.VerifyNoOtherCalls();
	}

	private sealed class ExposedLrt(IApplicationTransactionFactory transactionFactory)
		: OffersRefreshLrt(transactionFactory, NullLogger<OffersRefreshLrt>.Instance)
	{
		public Task Run(OffersRefreshState state) => DoWork(state);
	}
}
