using Microsoft.Extensions.DependencyInjection;
using Tests.Stubs;

namespace Tests;

internal static class CsvTestFiles
{
	private const string UploadsBucket = "uploads";

	public static string Upload(IServiceProvider serviceProvider, string header, IEnumerable<string> rows)
	{
		var fileName = $"{Guid.NewGuid():N}.csv";
		var csv = string.Join(Environment.NewLine, new[] { header }.Concat(rows));
		serviceProvider
			.GetRequiredService<S3StorageServiceStub>()
			.SetFile(
				UploadsBucket,
				fileName,
				csv);

		return fileName;
	}

	public static string Row(params object?[] values)
		=> string.Join(
			",",
			values.Select(x => Escape(x?.ToString() ?? string.Empty)));

	private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}
