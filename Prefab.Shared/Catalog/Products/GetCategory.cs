namespace Prefab.Shared.Catalog.Products;

public abstract class GetCategory
{
    public sealed record Request(string Slug);

    public sealed record Response(GetCategoryModels.CategoryDetailDto Category);
}
