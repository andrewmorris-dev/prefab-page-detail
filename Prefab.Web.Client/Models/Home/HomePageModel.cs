using Prefab.Web.Client.ViewModels.Catalog;

namespace Prefab.Web.Client.Models.Home;

public sealed class HomePageModel
{
    public IReadOnlyList<ProductCardModel> FeaturedProducts { get; set; } = Array.Empty<ProductCardModel>();

    public IReadOnlyList<CategoryCardModel> LatestCategories { get; set; } = Array.Empty<CategoryCardModel>();
}
