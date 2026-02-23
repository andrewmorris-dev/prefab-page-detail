namespace Prefab.Shared.Catalog.Products;

public abstract class GetCategoryModels
{
    public sealed record Request(
        string Slug,
        int? Page,
        int? PageSize,
        string? Sort,
        string? Direction);

    public sealed record Response(CategoryProductsResponse Result);

    public sealed record CategoryProductsResponse(
        CategoryDetailDto Category,
        IReadOnlyList<ProductCardDto> Products,
        int Total,
        int Page,
        int PageSize);

    public sealed record CategoryDetailDto(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        string? HeroImageUrl,
        string? Icon,
        bool IsLeaf,
        IReadOnlyList<CategoryNodeDto> Children);

    public sealed record CategoryNodeDto(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        string? HeroImageUrl,
        string? Icon,
        int DisplayOrder,
        bool IsFeatured,
        bool IsLeaf,
        IReadOnlyList<CategoryNodeDto> Children);

    public sealed record ProductCardDto(
        Guid Id,
        string Name,
        string Slug,
        decimal? FromPrice,
        string? PrimaryImageUrl,
        DateTimeOffset LastModifiedOn);
}
