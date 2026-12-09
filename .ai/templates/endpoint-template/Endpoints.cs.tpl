using Aether.Common.DTOs;
using Aether.Framework.Permissions;
using Aether.Modules.__Module__.Dtos;
using Aether.Modules.__Module__.Permissions;
using Aether.Modules.__Module__.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.__Module__.Endpoints;

public static class __Entity__Endpoints
{
    public static IEndpointRouteBuilder Map__Entity__Endpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/__route__").WithTags("__Module__").RequireAuthorization();

        group.MapGet("/", async (I__Entity__Service service, CancellationToken ct, int page = 1, int size = 20, string? search = null) =>
            Ok(await service.GetPageAsync(page, size, search, ct)))
            .RequirePermission(__Module__Permissions.Query);

        group.MapGet("/{id:guid}", async Task<Results<Ok<ApiResponse<__Entity__Dto>>, NotFound>> (Guid id, I__Entity__Service service, CancellationToken ct) =>
        {
            var item = await service.GetByIdAsync(id, ct);
            return item is not null
                ? TypedResults.Ok(new ApiResponse<__Entity__Dto>(0, "OK", item))
                : TypedResults.NotFound();
        })
            .RequirePermission(__Module__Permissions.Query);

        group.MapPost("/", async (Create__Entity__Request request, I__Entity__Service service, CancellationToken ct) =>
            TypedResults.Created("/api/__route__", new ApiResponse<__Entity__Dto>(0, "Created", await service.CreateAsync(request, ct))))
            .RequirePermission(__Module__Permissions.Create);

        group.MapPut("/{id:guid}", async (Guid id, Update__Entity__Request request, I__Entity__Service service, CancellationToken ct) =>
            Ok(await service.UpdateAsync(id, request, ct)))
            .RequirePermission(__Module__Permissions.Update);

        group.MapDelete("/{id:guid}", async (Guid id, I__Entity__Service service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Done();
        })
            .RequirePermission(__Module__Permissions.Delete);

        return app;
    }
}
