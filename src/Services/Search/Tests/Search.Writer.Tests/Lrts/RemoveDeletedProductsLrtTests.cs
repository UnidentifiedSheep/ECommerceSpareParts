using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Search.Abstractions.Options;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Lrts;

namespace Search.Writer.Tests.Lrts;

public class RemoveDeletedProductsLrtTests
{
	[Fact]
	public async Task Execute_DeletesProductsDeletedBeforeRetentionCutoff()
	{
		var now = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);
		var clock = new Mock<TimeProvider>();
		clock.Setup(value => value.GetUtcNow()).Returns(now);
		var writer = new Mock<IProductIndexWriter>();
		var token = TestContext.Current.CancellationToken;
		var options = Mock.Of<IOptionsMonitor<DeletedProductsCleanupOptions>>(value
			=> value.CurrentValue == new DeletedProductsCleanupOptions { RetentionDays = 3 });

		await new RemoveDeletedProductsLrt(
				writer.Object,
				options,
				clock.Object,
				NullLogger<RemoveDeletedProductsLrt>.Instance)
			.ExecuteAsync(Guid.Empty, Guid.Empty, token);

		writer.Verify(value => value.DeleteDeletedBefore(now.UtcDateTime.AddDays(-3), token), Times.Once);
	}
}
