using System.Net.Http.Json;

namespace Prefab.Shared.Catalog.Products;

public sealed class ProductClientHttp(HttpClient httpClient) : IProductClient, IPriceQuoteClient
{
    public async Task<GetCategoryTree.Response> GetCategoryTree(int? depth, CancellationToken cancellationToken)
    {
        var trimmedDepth = depth is > 0 ? depth : null;
        var path = "api/catalog/categories/tree";
        if (trimmedDepth.HasValue)
        {
            path = $"{path}?depth={trimmedDepth.Value}";
        }

        using var response = await httpClient.GetAsync(path, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<GetCategoryTree.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Category tree response payload was empty.");
    }

    public async Task<GetCategory.Response> GetCategory(string slug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        using var response = await httpClient.GetAsync($"api/catalog/categories/{slug.Trim()}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<GetCategory.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Category detail response payload was empty.");
    }

    public async Task<GetCategoryModels.Response> GetCategoryModels(string slug, int? page, int? pageSize, string? sort, string? direction, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var trimmedSlug = slug.Trim();
        var segments = new List<string>();
        if (page is > 0)
        {
            segments.Add($"page={page.Value}");
        }

        if (pageSize is > 0)
        {
            segments.Add($"pageSize={pageSize.Value}");
        }

        if (!string.IsNullOrWhiteSpace(sort))
        {
            segments.Add($"sort={Uri.EscapeDataString(sort.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(direction))
        {
            segments.Add($"dir={Uri.EscapeDataString(direction.Trim())}");
        }

        var path = $"api/catalog/categories/{trimmedSlug}/models";
        if (segments.Count > 0)
        {
            path = $"{path}?{string.Join('&', segments)}";
        }

        using var response = await httpClient.GetAsync(path, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<GetCategoryModels.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Category products response payload was empty.");
    }

    public async Task<GetProductDetail.Response> GetProductDetail(string slug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        using var response = await httpClient.GetAsync($"catalog/products/{slug.Trim()}/config", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<GetProductDetail.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Product response payload was empty.");
    }

    public Task<QuotePrice.Response> QuotePrice(QuotePrice.Request request, CancellationToken cancellationToken) =>
        Quote(request, cancellationToken);

    public async Task<QuotePrice.Response> Quote(QuotePrice.Request request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var response = await httpClient.PostAsJsonAsync("api/catalog/price-quotes", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<QuotePrice.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Quote response payload was empty.");
    }
}
