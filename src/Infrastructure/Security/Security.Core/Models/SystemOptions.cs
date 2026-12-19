using System.ComponentModel.DataAnnotations;

namespace Security.Core.Models;

public sealed class SystemOptions
{
	public const string SectionName = "System";

	[Required]
	public required Guid SystemId { get; init; }
}
