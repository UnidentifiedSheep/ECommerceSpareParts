namespace Api.Common.Models;

public static class ServiceInstance
{
	private const string VariableName = "SERVICE_INSTANCE_ID";

	public static string Id
		=> Environment.GetEnvironmentVariable(VariableName) is { Length: > 0 } id ? id : Environment.MachineName;
}
