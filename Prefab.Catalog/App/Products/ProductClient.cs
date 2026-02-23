using Prefab.Handler;
using Prefab.Shared.Catalog.Products;

namespace Prefab.Catalog.App.Products;

public sealed class ProductClient(HandlerInvoker handler) : IProductClient, IPriceQuoteClient
{
    public Task<GetCategoryTree.Response> GetCategoryTree(int? depth, CancellationToken cancellationToken)
    {
        return handler.Execute<Categories.GetCategoryTree.Request, GetCategoryTree.Response>(
            new Categories.GetCategoryTree.Request(depth),
            cancellationToken);
    }

    public Task<GetCategory.Response> GetCategory(string slug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        return handler.Execute<Categories.GetCategory.Request, GetCategory.Response>(
            new Categories.GetCategory.Request(slug.Trim()),
            cancellationToken);
    }

    public Task<GetCategoryModels.Response> GetCategoryModels(string slug, int? page, int? pageSize, string? sort, string? direction, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        var request = new Categories.GetCategoryModels.Request(slug.Trim(), page, pageSize, sort, direction);
        return handler.Execute<Categories.GetCategoryModels.Request, GetCategoryModels.Response>(request, cancellationToken);
    }

    public Task<GetProductDetail.Response> GetProductDetail(string slug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        return handler.Execute<string, GetProductDetail.Response>(slug.Trim(), cancellationToken);
    }

    public Task<QuotePrice.Response> QuotePrice(QuotePrice.Request request, CancellationToken cancellationToken) =>
        Quote(request, cancellationToken);

    public Task<QuotePrice.Response> Quote(QuotePrice.Request request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return handler.Execute<QuotePrice.Request, QuotePrice.Response>(request, cancellationToken);
    }
}
