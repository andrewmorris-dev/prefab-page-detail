using System.Text.RegularExpressions;
using Prefab.Catalog.Domain.Entities;
using CategoryDtos = Prefab.Shared.Catalog.Products.GetCategoryModels;

namespace Prefab.Catalog.App.Categories;

/// <summary>
/// Builds ordered category hierarchies and provides access helpers for rendering browse DTOs.
/// </summary>
internal sealed class CategoryTreeBuilder
{
    private static readonly Regex NonSlugCharacters = new("[^a-z0-9]+", RegexOptions.Compiled);

    private readonly List<Category> _rootCategories;
    private readonly Dictionary<Guid, List<Category>> _childrenByParent;
    private readonly Dictionary<Guid, Category> _categoryById;
    private readonly Dictionary<string, Category> _categoryBySlug;

    internal CategoryTreeBuilder(IEnumerable<Category> categories)
    {
        var active = categories
            .Where(category => category.DeletedOn == null)
            .ToList();

        _categoryById = active.ToDictionary(category => category.Id);
        _rootCategories = OrderCategories(active.Where(category => category.ParentId is null)).ToList();
        _childrenByParent = active
            .Where(category => category.ParentId.HasValue)
            .GroupBy(category => category.ParentId!.Value)
            .ToDictionary(
                group => group.Key,
                group => OrderCategories(group).ToList());

        _categoryBySlug = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in active)
        {
            var slug = CreateSlug(category);
            if (_categoryBySlug.ContainsKey(slug))
            {
                continue;
            }

            _categoryBySlug[slug] = category;
        }
    }

    internal Category? FindBySlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        var normalized = NormalizeSlug(slug);
        return _categoryBySlug.TryGetValue(normalized, out var category) ? category : null;
    }

    internal bool TryGetCategory(Guid id, out Category category) => _categoryById.TryGetValue(id, out category!);

    internal bool IsLeaf(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);

        return !_childrenByParent.TryGetValue(category.Id, out var children) || children.Count == 0;
    }

    internal string GetSlug(Category category) => CreateSlug(category);

    internal IReadOnlyList<CategoryDtos.CategoryNodeDto> BuildTree(Guid? parentId, int? depth) =>
        BuildNodes(parentId, NormalizeDepth(depth));

    internal CategoryDtos.CategoryDetailDto CreateDetail(Category category, int? depth)
    {
        ArgumentNullException.ThrowIfNull(category);

        var slug = GetSlug(category);
        var children = BuildNodes(category.Id, NormalizeDepth(depth));

        return new CategoryDtos.CategoryDetailDto(
            category.Id,
            category.Name,
            slug,
            category.Description,
            category.HeroImageUrl,
            category.Icon,
            IsLeaf(category),
            children);
    }

    private IReadOnlyList<CategoryDtos.CategoryNodeDto> BuildNodes(Guid? parentId, int depth)
    {
        if (depth <= 0)
        {
            return [];
        }

        IReadOnlyList<Category> source;
        if (parentId is null)
        {
            source = _rootCategories;
        }
        else if (!_childrenByParent.TryGetValue(parentId.Value, out var children) || children.Count == 0)
        {
            return [];
        }
        else
        {
            source = children;
        }

        if (source.Count == 0)
        {
            return [];
        }

        var remainingDepth = depth == int.MaxValue ? int.MaxValue : depth - 1;
        var nodes = new List<CategoryDtos.CategoryNodeDto>(source.Count);

        foreach (var child in source)
        {
            var childNodes = remainingDepth <= 0
                ? []
                : BuildNodes(child.Id, remainingDepth);

            nodes.Add(new CategoryDtos.CategoryNodeDto(
                child.Id,
                child.Name,
                GetSlug(child),
                child.Description,
                child.HeroImageUrl,
                child.Icon,
                child.DisplayOrder,
                child.IsFeatured,
                IsLeaf(child),
                childNodes));
        }

        return nodes;
    }

    private static IEnumerable<Category> OrderCategories(IEnumerable<Category> categories) =>
        categories
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name);

    private static int NormalizeDepth(int? depth) =>
        depth.HasValue && depth.Value > 0 ? depth.Value : int.MaxValue;

    private static string CreateSlug(Category category)
    {
        if (!string.IsNullOrWhiteSpace(category.Slug))
        {
            return NormalizeSlug(category.Slug);
        }

        return Slugify(category.Name);
    }

    private static string NormalizeSlug(string slug) => slug.Trim().ToLowerInvariant();

    private static string Slugify(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim().ToLowerInvariant();
        var sanitized = NonSlugCharacters.Replace(trimmed, "-");
        return sanitized.Trim('-');
    }
}

