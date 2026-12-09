using Application.Common.Dtos;
using HotChocolate;

namespace Main.Api.GraphQl.Jobs.Types;

[GraphQLName("SingleRunJobInfo")]
public sealed class GqlSingleRunJobInfo(JobInfoDto info) : GqlJobInfo(info);
