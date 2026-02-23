using Prefab.Handler;
using Prefab.Shared.Catalog.Categories;

namespace Prefab.Catalog.App.Categories;

public sealed class CategoryClient(HandlerInvoker handler) : ICategoryClient
{
    public async Task<Shared.Catalog.Categories.GetCategories.Response> GetCategories(CancellationToken cancellationToken)
    {
        var response = await handler.Execute<Shared.Catalog.Categories.GetCategories.Response>(cancellationToken);
        return response;
    }

    public async Task<Shared.Catalog.Categories.CreateCategory.Response> CreateCategory(Shared.Catalog.Categories.CreateCategory.Request request, CancellationToken cancellationToken)
    {
        var response =await handler.Execute<Shared.Catalog.Categories.CreateCategory.Request, Shared.Catalog.Categories.CreateCategory.Response>(request, cancellationToken);
        return response;
    }
}
