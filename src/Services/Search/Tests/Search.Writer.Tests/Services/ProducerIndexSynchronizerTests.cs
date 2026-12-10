using Moq;
using Search.Entities;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Services.IndexSynchronizers;

namespace Search.Writer.Tests.Services;

public class ProducerIndexSynchronizerTests
{
	[Fact]
	public async Task Reindex_UpsertsFoundProducersAndDeletesMissingOnes()
	{
		var token = TestContext.Current.CancellationToken;
		var found = new Producer { Id = 1, Name = "Mann" };
		var provider = new Mock<IProducerSearchDocumentProvider>();
		provider.Setup(value => value.GetByIds(It.IsAny<IEnumerable<int>>(), token))
			.ReturnsAsync(new Dictionary<int, Producer?> { [1] = found, [2] = null });
		var writer = new Mock<IProducerIndexWriter>();

		await new ProducerIndexSynchronizer(provider.Object, writer.Object).Reindex([1, 2], token);

		writer.Verify(value => value.Upsert(
			It.Is<IReadOnlyCollection<Producer>>(producers => producers.SequenceEqual(new[] { found })),
			token));
		writer.Verify(value => value.Delete(
			It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 2 })),
			token));
	}
}
