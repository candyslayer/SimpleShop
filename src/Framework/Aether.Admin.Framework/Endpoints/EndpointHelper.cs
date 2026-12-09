using Aether.Common.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Aether.Framework.Endpoints;

public static class EndpointHelper
{
    public static Ok<ApiResponse<T>> Ok<T>(T data) => TypedResults.Ok(new ApiResponse<T>(0, "OK", data));
    public static Ok<ApiResponse<string>> Done() => Ok("OK");
}
