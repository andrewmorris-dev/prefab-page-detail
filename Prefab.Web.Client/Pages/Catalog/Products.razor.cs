using Microsoft.AspNetCore.Components;
using Prefab.Web.Client.Models.Catalog;
using Prefab.Web.Client.Services;

namespace Prefab.Web.Client.Pages.Catalog;

public partial class Products
{
    private string? _currentSlug;

    [Inject]
    private IProductListingService ProductListingService { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "category-slug")]
    public string? CategorySlug { get; set; }

    protected bool IsLoading { get; private set; } = true;

    protected ProductListingModel Page { get; private set; } = new();

    protected string PageTitle => string.IsNullOrWhiteSpace(Page.Category.Name)
        ? "Products"
        : $"{Page.Category.Name} Products";

    protected string LegendText
    {
        get
        {
            var total = EffectiveTotal;
            if (total == 0 || Page.Products.Count == 0)
            {
                return "Showing 0 products";
            }

            var pageSize = EffectivePageSize;
            var startIndex = ((CurrentPage - 1) * pageSize) + 1;
            var endIndex = Math.Min(total, startIndex + Page.Products.Count - 1);

            return $"Showing {startIndex}-{endIndex} of {total} products";
        }
    }

    protected int CurrentPage => Page.Page > 0 ? Page.Page : 1;

    protected int TotalPages => EffectiveTotal == 0 ? 0 : (int)Math.Ceiling(EffectiveTotal / (double)EffectivePageSize);

    protected bool HasPreviousPage => CurrentPage > 1;

    protected bool HasNextPage => TotalPages > CurrentPage;

    protected IReadOnlyList<int> VisiblePageNumbers => BuildVisiblePages();

    private int EffectiveTotal => Page.Total > 0 ? Page.Total : Page.Products.Count;

    private int EffectivePageSize => Page.PageSize > 0 ? Page.PageSize : Math.Max(Page.Products.Count, 1);

    protected override async Task OnParametersSetAsync()
    {
        var normalizedSlug = string.IsNullOrWhiteSpace(CategorySlug)
            ? null
            : CategorySlug.Trim().ToLowerInvariant();

        if (string.Equals(_currentSlug, normalizedSlug, StringComparison.Ordinal))
        {
            return;
        }

        _currentSlug = normalizedSlug;

        if (string.IsNullOrWhiteSpace(normalizedSlug))
        {
            Page = new ProductListingModel();
            IsLoading = false;
            return;
        }

        IsLoading = true;
        var result = await Execute(ct => ProductListingService.GetCategoryProducts(normalizedSlug, ct), CancellationToken.None);

        Page = result.IsSuccess && result.Value is { } value
            ? value
            : new ProductListingModel();

        IsLoading = false;
    }

    private IReadOnlyList<int> BuildVisiblePages()
    {
        if (TotalPages <= 1)
        {
            return [];
        }

        const int maxPagesToShow = 5;
        var first = Math.Max(1, CurrentPage - 2);
        var last = Math.Min(TotalPages, first + maxPagesToShow - 1);
        first = Math.Max(1, last - maxPagesToShow + 1);

        var pages = new List<int>(last - first + 1);
        for (var page = first; page <= last; page++)
        {
            pages.Add(page);
        }

        return pages;
    }
}
