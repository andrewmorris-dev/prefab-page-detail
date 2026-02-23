using System.Net.Http.Json;

namespace Prefab.Shared.Catalog.Categories;

public sealed class CategoryClientHttp(HttpClient httpClient) : ICategoryClient
{
    public async Task<GetCategories.Response> GetCategories(CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync("api/catalog/categories", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<GetCategories.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Received an empty response when requesting categories.");
    }

    public async Task<CreateCategory.Response> CreateCategory(CreateCategory.Request request, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync("api/catalog/categories", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RemoteProblemException(response.StatusCode, body);
        }

        return await response.Content.ReadFromJsonAsync<CreateCategory.Response>(cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException("Received an empty response when creating a category.");
    }
}
