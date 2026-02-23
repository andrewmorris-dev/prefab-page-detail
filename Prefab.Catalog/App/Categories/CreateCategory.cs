using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Prefab.Catalog.Data;
using Prefab.Catalog.Domain.Entities;
using Prefab.Catalog.Domain.Services;
using Prefab.Endpoints;
using Prefab.Shared.Catalog;
using Prefab.Shared.Catalog.Categories;
using Prefab.Handler;

namespace Prefab.Catalog.App.Categories;

internal class CreateCategory : Shared.Catalog.Categories.CreateCategory
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/catalog/categories", async (ICategoryClient categoryClient, Request request, CancellationToken cancellationToken) =>
            {
                var response = await categoryClient.CreateCategory(request, cancellationToken);
                return Results.Ok(response);
            })
            .WithModuleName<IModuleClient>(nameof(CreateCategory))
            .WithTags(nameof(Categories));
        }
    }
    
    internal sealed class Handler(ICatalogDbContextFactory dbFactory, IUniqueChecker checker, IHandlerContextAccessor accessor) : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            await using var db = await dbFactory.CreateWritableAsync(cancellationToken);

            var category = await Category.Create(
                request.Name,
                request.Description,
                checker, cancellationToken);

            db.Categories.Add(category);
            await db.SaveChangesAsync(cancellationToken);

            var response = new Response(category.Id);

            return response;
        }
    }
}

