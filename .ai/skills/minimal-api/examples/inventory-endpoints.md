# Real Minimal API Example (`Aether.Admin.Inventory`)

Extracted from `src/Modules/Aether.Admin.Inventory/Endpoints/InventoryEndpoints.cs`:

```csharp
using Aether.Common.DTOs;
using Aether.Framework.Permissions;
using Aether.Modules.Inventory.Dtos;
using Aether.Modules.Inventory.Permissions;
using Aether.Modules.Inventory.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Inventory.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory").WithTags("Inventory").RequireAuthorization();

        // Paged GET
        group.MapGet("/", async (IInventoryService service, CancellationToken ct, int page = 1, int size = 20, string? search = null) =>
            Ok(await service.GetPageAsync(page, size, search, ct)))
            .RequirePermission(InventoryPermissions.Query);

        // Single item GET with 404 support
        group.MapGet("/{id:guid}", async Task<Results<Ok<ApiResponse<InventoryItemDto>>, NotFound>> (Guid id, IInventoryService service, CancellationToken ct) =>
        {
            var item = await service.GetByIdAsync(id, ct);
            return item is not null
                ? TypedResults.Ok(new ApiResponse<InventoryItemDto>(0, "OK", item))
                : TypedResults.NotFound();
        })
            .RequirePermission(InventoryPermissions.Query);

        // POST (Create)
        group.MapPost("/", async (CreateInventoryItemRequest request, IInventoryService service, CancellationToken ct) =>
            TypedResults.Created("/api/inventory", new ApiResponse<InventoryItemDto>(0, "Created", await service.CreateAsync(request, ct))))
            .RequirePermission(InventoryPermissions.Create);

        // PUT (Update with optimistic concurrency Version)
        group.MapPut("/{id:guid}", async (Guid id, UpdateInventoryItemRequest request, IInventoryService service, CancellationToken ct) =>
            Ok(await service.UpdateAsync(id, request, ct)))
            .RequirePermission(InventoryPermissions.Update);

        // DELETE
        group.MapDelete("/{id:guid}", async (Guid id, IInventoryService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Done();
        })
            .RequirePermission(InventoryPermissions.Delete);

        return app;
    }
}
```
