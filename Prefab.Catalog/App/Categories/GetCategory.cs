using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Prefab.Catalog.Data;
using Prefab.Catalog.Domain.Exceptions;
using Prefab.Endpoints;
using Prefab.Handler;
using Prefab.Module;
using Prefab.Shared.Catalog.Products;

namespace Prefab.Catalog.App.Categories;

/// <summary>
/// Returns a single category node with its direct children.
/// </summary>
public class GetCategory : Prefab.Shared.Catalog.Products.GetCategory
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(
                    "/api/catalog/categories/{slug}",
                    async (IProductClient productClient, string slug, CancellationToken cancellationToken) =>
                    {
                        try
                        {
                            var response = await productClient.GetCategory(slug, cancellationToken);
                            return Results.Ok(response);
                        }
                        catch (CatalogNotFoundException ex)
                        {
                            return Results.NotFound(ApiProblemDetails.NotFound(ex.Resource, ex.Identifier, ex.Message));
                        }
                    })
                .WithModuleName<IModule>(nameof(GetCategory))
                .WithTags("Categories");
        }
    }

    internal sealed class Handler(ICatalogDbContextFactory dbFactory, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentException.ThrowIfNullOrWhiteSpace(request.Slug);

            var normalizedSlug = request.Slug.Trim();

            await using var db = await dbFactory.CreateReadOnlyAsync(cancellationToken);

            var categories = await db.Categories
                .Where(category => category.DeletedOn == null)
                .OrderBy(category => category.DisplayOrder)
                .ThenBy(category => category.Name)
                .ToListAsync(cancellationToken);

            var tree = new CategoryTreeBuilder(categories);
            var category = tree.FindBySlug(normalizedSlug) ??
                           throw new CatalogNotFoundException("Category", normalizedSlug);

            var detail = tree.CreateDetail(category, depth: null);
            return new Response(detail);
        }
    }
}

