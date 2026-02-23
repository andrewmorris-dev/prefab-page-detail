namespace Prefab.Shared.Catalog.Categories;

public interface ICategoryClient
{
    Task<GetCategories.Response> GetCategories(CancellationToken cancellationToken);
    Task<CreateCategory.Response> CreateCategory(CreateCategory.Request request, CancellationToken cancellationToken);
}