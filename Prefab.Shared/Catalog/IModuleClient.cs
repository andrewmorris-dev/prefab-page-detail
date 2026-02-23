using Prefab.Shared.Catalog.Categories;

namespace Prefab.Shared.Catalog;

public interface IModuleClient
{
    public ICategoryClient Category { get; }

    public Products.IProductClient Product { get; }

    public Products.IPriceQuoteClient PriceQuote { get; }
}
