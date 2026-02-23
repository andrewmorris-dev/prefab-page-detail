namespace Prefab.Shared.Catalog.Products;

public abstract class GetCategoryTree
{
    public sealed record Request(int? Depth);

    public sealed record Response(IReadOnlyList<GetCategoryModels.CategoryNodeDto> Categories);
}
