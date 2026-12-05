using System.Text.Json;
using Application.Common.Interfaces;
using Application.Common.LRT;
using Main.Modules.Product.Application.Lrts.Base;
using Tests.Jobs;
using Tests.TestContainers.Combined;

namespace Tests;

public abstract class CsvLrtIntegrationTest<TLrt>(CombinedContainerFixture fixture)
	: LrtIntegrationTest<TLrt>(fixture) where TLrt : class, ILrtNamedObject
{
	protected Task<LrtExecutionResult> ExecuteCsv<TInputState>(
		string header,
		IEnumerable<string> rows,
		Func<string, TInputState> createState) where TInputState : ICsvImportInputState
	{
		var fileName = CsvTestFiles.Upload(Scope.ServiceProvider, header, rows);

		return ExecuteLrt(
			JsonSerializer.Serialize(createState(fileName)),
			cancellationToken: CancellationToken);
	}

	protected static string CsvRow(params object?[] values) => CsvTestFiles.Row(values);
}

public abstract class CsvLrtIntegrationTest<TLrt, TInputState, TState>(CombinedContainerFixture fixture)
	: LrtIntegrationTest<TLrt, TInputState, TState>(fixture)
	where TLrt : LrtBase<TInputState, TState>
	where TInputState : class, IInputState, ICsvImportInputState
	where TState : class
{
	protected Task<LrtExecutionResult<TState>> ExecuteCsv(
		string header,
		IEnumerable<string> rows,
		Func<string, TInputState> createState)
		=> ExecuteLrt(createState(CsvTestFiles.Upload(Scope.ServiceProvider, header, rows)));

	protected static string CsvRow(params object?[] values) => CsvTestFiles.Row(values);
}
