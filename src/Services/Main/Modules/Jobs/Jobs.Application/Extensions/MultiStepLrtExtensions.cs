using Application.Common.Interfaces.Lrt;
using Application.Common.LRT;
using Application.Common.Models.Lrt;

namespace Main.Modules.Jobs.Application.Extensions;

public static class MultiStepLrtExtensions
{
	public static IReadOnlyList<LrtStepDefinition> GetStepDefinitions(this IMultiStepLrt lrt)
	{
		var builder = new MultiStepJobBuilder();
		lrt.ConfigureSteps(builder);
		return builder.Steps;
	}
}
