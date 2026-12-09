using FluentAssertions;

namespace Main.ArchTests;

public class ModuleResourcesTests
{
	private static readonly string[] HostProjects =
	[
		"Main.Api/Main.Api.csproj",
		"Main.Worker/Main.Worker.csproj",
		"Main.Tests/Main.Tests.csproj"
	];

	public static TheoryData<string> Hosts => new(HostProjects);

	[Theory]
	[MemberData(nameof(Hosts))]
	public void Host_DoesNotRedeclareLocalizationOfReferencedProjects(string hostProject)
	{
		var csproj = File.ReadAllText(Path.Combine(SolutionLayout.RepositoryRoot, "src", "Services", "Main", hostProject));

		csproj.Should()
			.NotContain(
				"<LocanResource",
				$"{hostProject} receives localization from referenced projects; redeclaring it loads the same keys twice");
	}

	[Fact]
	public void ProjectsWithLocalization_CopyTheirResourcesByConvention()
	{
		var projects = Directory
			.EnumerateFiles(Path.Combine(SolutionLayout.RepositoryRoot, "src"), "*.csproj", SearchOption.AllDirectories)
			.Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
			.Where(path => Directory.Exists(Path.Combine(Path.GetDirectoryName(path)!, "Localization")) &&
				Directory.EnumerateFiles(
						Path.Combine(Path.GetDirectoryName(path)!, "Localization"),
						"*.json",
						SearchOption.AllDirectories)
					.Any())
			.Select(path => (Path: Path.GetRelativePath(SolutionLayout.RepositoryRoot, path), Content: File.ReadAllText(path)))
			.ToList();
		projects.Should().NotBeEmpty();

		var violations = projects
			.SelectMany(project => Violations(project.Content).Select(reason => $"{project.Path}: {reason}"))
			.ToList();

		violations.Should().BeEmpty();
	}

	private static IEnumerable<string> Violations(string csproj)
	{
		if (!csproj.Contains("Include=\"Locan.Generator\""))
			yield return "must reference Locan.Generator to deliver its Localization resources";
		if (csproj.Contains("CopyToOutput=\"false\""))
			yield return "must not disable CopyToOutput for its Localization resources";
		if (csproj.Contains("<EnableDefaultLocanResourceItems>false"))
			yield return "must not disable default Locan resource items";
	}
}
