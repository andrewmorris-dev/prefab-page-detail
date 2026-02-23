using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Prefab.Catalog.Data;
using Prefab.Endpoints;
using Prefab.Handler;
using Prefab.Module;
using Prefab.Shared.Catalog.Products;

namespace Prefab.Catalog.App.Categories;

/// <summary>
/// Returns the category hierarchy for browse experiences.
/// </summary>
public class GetCategoryTree : Prefab.Shared.Catalog.Products.GetCategoryTree
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(
                    "/api/catalog/categories/tree",
                    async (IProductClient productClient, int? depth, CancellationToken cancellationToken) =>
                    {
                        var response = await productClient.GetCategoryTree(depth, cancellationToken);
                        return Results.Ok(response);
                    })
                .WithModuleName<IModule>(nameof(GetCategoryTree))
                .WithTags("Categories");
        }
    }

    internal sealed class Handler(ICatalogDbContextFactory dbFactory, IHandlerContextAccessor accessor) : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            await using var db = await dbFactory.CreateReadOnlyAsync(cancellationToken);

            var categories = await db.Categories
                .Where(category => category.DeletedOn == null)
                .OrderBy(category => category.DisplayOrder)
                .ThenBy(category => category.Name)
                .ToListAsync(cancellationToken);

            var tree = new CategoryTreeBuilder(categories);
            var nodes = tree.BuildTree(parentId: null, request.Depth);

            return new Response(nodes);
        }
    }
}

