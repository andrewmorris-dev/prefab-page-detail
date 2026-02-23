namespace Prefab.Shared.Catalog.Products;

public interface IProductClient
{
    Task<GetCategoryTree.Response> GetCategoryTree(int? depth, CancellationToken cancellationToken);

    Task<GetCategory.Response> GetCategory(string slug, CancellationToken cancellationToken);

    Task<GetCategoryModels.Response> GetCategoryModels(string slug, int? page, int? pageSize, string? sort, string? direction, CancellationToken cancellationToken);

    Task<GetProductDetail.Response> GetProductDetail(string slug, CancellationToken cancellationToken);

    Task<QuotePrice.Response> QuotePrice(QuotePrice.Request request, CancellationToken cancellationToken);
}

public interface IPriceQuoteClient
{
    Task<QuotePrice.Response> Quote(QuotePrice.Request request, CancellationToken cancellationToken);
}
