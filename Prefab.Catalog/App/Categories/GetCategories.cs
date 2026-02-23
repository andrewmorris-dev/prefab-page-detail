using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Prefab.Catalog.Data;
using Prefab.Endpoints;
using Prefab.Handler;
using Prefab.Module;
using Prefab.Shared.Catalog.Categories;

namespace Prefab.Catalog.App.Categories;

public class GetCategories : Prefab.Shared.Catalog.Categories.GetCategories
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/catalog/categories", async (ICategoryClient categoryClient, CancellationToken cancellationToken) =>
            {
                var response = await categoryClient.GetCategories(cancellationToken);
                return response;
            })
            .WithModuleName<IModule>(nameof(GetCategories))
            .WithTags(nameof(Categories));
        }
    }
    
    internal sealed class Handler(ICatalogDbContextFactory dbFactory, IHandlerContextAccessor  accessor) : HandlerBase(accessor), IHandler<Response>
    {
        public async Task<Response> Execute(CancellationToken cancellationToken)
        {
            await using var db = await dbFactory.CreateReadOnlyAsync(cancellationToken);

            var categories = await db.Categories
                .GroupJoin(
                    db.Categories,
                    child => child.ParentId,
                    parent => parent.Id,
                    (child, parents) => new
                    {
                        Child = child,
                        ParentName = parents.Select(parent => parent.Name).FirstOrDefault()
                    })
                .Select(x => new ListItem(
                    x.Child.Id,
                    x.Child.Name,
                    x.ParentName ?? string.Empty))
                .ToListAsync(cancellationToken);

            var response = new Response(categories);
            return response;
        }
    }
}
