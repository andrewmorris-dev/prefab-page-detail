using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Prefab.Base.Catalog.Products;
using Prefab.Catalog.Data;
using Prefab.Catalog.Domain.Entities;
using Prefab.Catalog.Domain.Exceptions;
using Prefab.Endpoints;
using Prefab.Handler;
using Prefab.Module;
using Prefab.Shared.Catalog.Products;
using SharedBrowse = Prefab.Shared.Catalog.Products.GetCategoryModels;

namespace Prefab.Catalog.App.Categories;

/// <summary>
/// Lists product model cards for a category slug, including a computed “from price” for browse screens.
/// </summary>
public class GetCategoryModels : SharedBrowse
{
    private static readonly Regex SlugRegex = new(ProductRules.SlugPattern, RegexOptions.Compiled);
    private static readonly Regex NonSlugCharacters = new("[^a-z0-9]+", RegexOptions.Compiled);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(
                    "/api/catalog/categories/{slug}/models",
                    async (
                        IProductClient productClient,
                        string slug,
                        int? page,
                        int? pageSize,
                        string? sort,
                        string? dir,
                        CancellationToken cancellationToken) =>
                    {
                        try
                        {
                            var response = await productClient.GetCategoryModels(slug, page, pageSize, sort, dir, cancellationToken);
                            return Results.Ok(response);
                        }
                        catch (CatalogConflictException conflict)
                        {
                            return Results.Conflict(ApiProblemDetails.Conflict(conflict.Message, conflict.Resource, conflict.Identifier));
                        }
                        catch (CatalogNotFoundException ex)
                        {
                            return Results.NotFound(ApiProblemDetails.NotFound(ex.Resource, ex.Identifier, ex.Message));
                        }
                    })
                .WithModuleName<IModule>(nameof(GetCategoryModels))
                .WithTags("Products");
        }
    }

    internal sealed class Handler(ICatalogDbContextFactory dbFactory, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentException.ThrowIfNullOrWhiteSpace(request.Slug);

            var normalizedSlug = request.Slug.Trim();

            await using var db = await dbFactory.CreateReadOnlyAsync(cancellationToken);

            var categories = await db.Categories
                .Where(category => category.DeletedOn == null)
                .OrderBy(category => category.DisplayOrder)
                .ThenBy(category => category.Name)
                .ToListAsync(cancellationToken);

            if (categories.Count == 0)
            {
                throw new CatalogNotFoundException("Category", normalizedSlug);
            }

            var tree = new CategoryTreeBuilder(categories);
            var category = tree.FindBySlug(normalizedSlug) ??
                           throw new CatalogNotFoundException("Category", normalizedSlug);

            if (!tree.IsLeaf(category))
            {
                throw new CatalogConflictException("Category", tree.GetSlug(category), "Category is not a leaf.");
            }

            var models = await db.Products
                .Where(product => product.DeletedOn == null &&
                                   product.Kind == ProductKind.Model &&
                                   product.Categories.Any(placement => placement.CategoryId == category.Id && placement.IsPrimary))
                .Include(product => product.Variants)
                .ToListAsync(cancellationToken);

            var cards = models
                .Select(CreateCard)
                .ToList();

            var orderedCards = OrderCards(cards, request.Sort, request.Direction);

            var page = request.Page.HasValue && request.Page.Value > 0 ? request.Page.Value : 1;
            var pageSize = request.PageSize.HasValue && request.PageSize.Value > 0
                ? request.PageSize.Value
                : orderedCards.Count == 0 ? 1 : orderedCards.Count;

            var skip = (page - 1) * pageSize;
            var pagedCards = skip >= orderedCards.Count
                ? new List<SharedBrowse.ProductCardDto>()
                : orderedCards.Skip(skip).Take(pageSize).ToList();

            var categoryDetail = tree.CreateDetail(category, depth: 1);
            var payload = new SharedBrowse.CategoryProductsResponse(
                categoryDetail,
                pagedCards,
                orderedCards.Count,
                page,
                pageSize);

            return new Response(payload);
        }

        private static SharedBrowse.ProductCardDto CreateCard(Product model)
        {
            var fromPrice = CalculateFromPrice(model);

            var slug = !string.IsNullOrWhiteSpace(model.Slug)
                ? model.Slug.Trim().ToLowerInvariant()
                : Slugify(model.Name);

            return new SharedBrowse.ProductCardDto(
                model.Id,
                model.Name,
                slug,
                fromPrice,
                PrimaryImageUrl: null,
                model.LastModifiedOn);
        }

        private static List<SharedBrowse.ProductCardDto> OrderCards(
            List<SharedBrowse.ProductCardDto> cards,
            string? sort,
            string? direction)
        {
            var sortKey = string.IsNullOrWhiteSpace(sort) ? "name" : sort.Trim().ToLowerInvariant();
            var dirKey = string.IsNullOrWhiteSpace(direction) ? "asc" : direction.Trim().ToLowerInvariant();

            IEnumerable<SharedBrowse.ProductCardDto> ordered = sortKey switch
            {
                "price" => cards
                    .OrderBy(card => card.FromPrice ?? decimal.MaxValue)
                    .ThenBy(card => card.Name),
                _ => cards
                    .OrderBy(card => card.Name, StringComparer.OrdinalIgnoreCase)
            };

            if (dirKey == "desc")
            {
                ordered = sortKey switch
                {
                    "price" => cards
                        .OrderByDescending(card => card.FromPrice ?? decimal.MinValue)
                        .ThenByDescending(card => card.Name, StringComparer.OrdinalIgnoreCase),
                    _ => cards
                        .OrderByDescending(card => card.Name, StringComparer.OrdinalIgnoreCase)
                };
            }

            return ordered.ToList();
        }

        private static decimal CalculatePercentScopeBase(PercentScope? scope, decimal basePrice, decimal numericTotal) =>
            scope switch
            {
                PercentScope.NumericOnly => numericTotal,
                PercentScope.BasePlusNumeric => basePrice + numericTotal,
                _ => basePrice
            };

        private static decimal? CalculateFromPrice(Product model)
        {
            var activeOptions = model.Options
                .Where(option => option.DeletedOn == null)
                .ToList();

            var basePrice = model.Price ?? 0m;
            var numericTotal = activeOptions
                .Where(option => option.DataType == OptionDataType.Number)
                .Sum(CalculateNumberOptionMinDelta);

            var choiceTotal = activeOptions
                .Where(option => option.DataType == OptionDataType.Choice)
                .Sum(option => CalculateChoiceOptionMinDelta(option, basePrice, numericTotal));

            var total = basePrice + numericTotal + choiceTotal;
            return Math.Round(total, 2, MidpointRounding.AwayFromZero);
        }

        private static decimal CalculateNumberOptionMinDelta(OptionDefinition option)
        {
            var quantity = option.Min ?? 0m;

            if (option.Step is > 0)
            {
                var step = option.Step.Value;
                quantity = Math.Ceiling(quantity / step) * step;
                if (option.Min.HasValue)
                {
                    quantity = Math.Max(quantity, option.Min.Value);
                }
            }

            if (option.Max.HasValue && quantity > option.Max.Value)
            {
                quantity = option.Max.Value;
            }

            var applicableTier = option.Tiers
                .Where(tier => tier.DeletedOn == null && quantity >= tier.FromInclusive && (tier.ToInclusive == null || quantity <= tier.ToInclusive.Value))
                .OrderByDescending(tier => tier.FromInclusive)
                .FirstOrDefault();

            var rate = applicableTier?.UnitRate ?? option.PricePerUnit ?? 0m;
            var flat = applicableTier?.FlatDelta ?? 0m;

            return (rate * quantity) + flat;
        }

        private static decimal CalculateChoiceOptionMinDelta(OptionDefinition option, decimal basePrice, decimal numericTotal)
        {
            var values = option.Values
                .Where(value => value.DeletedOn == null)
                .ToList();

            if (values.Count == 0)
            {
                return 0m;
            }

            decimal? minAbsolute = null;
            decimal? minPercent = null;

            foreach (var value in values)
            {
                var delta = value.PriceDelta ?? 0m;

                if (value.PriceDeltaKind == PriceDeltaKind.Absolute)
                {
                    minAbsolute = minAbsolute.HasValue ? Math.Min(minAbsolute.Value, delta) : delta;
                    continue;
                }

                var scopeBase = CalculatePercentScopeBase(option.PercentScope, basePrice, numericTotal);
                var percentDelta = scopeBase * (delta / 100m);
                minPercent = minPercent.HasValue ? Math.Min(minPercent.Value, percentDelta) : percentDelta;
            }

            if (minAbsolute.HasValue && minPercent.HasValue)
            {
                return Math.Min(minAbsolute.Value, minPercent.Value);
            }

            return minAbsolute ?? minPercent ?? 0m;
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        private static readonly string[] AllowedSorts = ["name", "price"];
        private static readonly string[] AllowedDirections = ["asc", "desc"];

        public Validator()
        {
            RuleFor(request => request.Slug)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Slug is required.")
                .Must(slug => slug is null || slug.Trim().Length <= ProductRules.SlugMaxLength)
                .WithMessage($"Slug cannot exceed {ProductRules.SlugMaxLength} characters.")
                .Must(IsValidSlug)
                .WithMessage("Slug must use lowercase letters, numbers, and hyphens.");

            RuleFor(request => request.Page)
                .GreaterThan(0)
                .When(request => request.Page.HasValue)
                .WithMessage("Page must be greater than zero.");

            RuleFor(request => request.PageSize)
                .GreaterThan(0)
                .When(request => request.PageSize.HasValue)
                .WithMessage("PageSize must be greater than zero.");

            RuleFor(request => request.Sort)
                .Must(sort => string.IsNullOrWhiteSpace(sort) || AllowedSorts.Contains(sort.Trim().ToLowerInvariant()))
                .WithMessage("Sort must be 'name' or 'price'.");

            RuleFor(request => request.Direction)
                .Must(dir => string.IsNullOrWhiteSpace(dir) || AllowedDirections.Contains(dir.Trim().ToLowerInvariant()))
                .WithMessage("Direction must be 'asc' or 'desc'.");
        }

        private static bool IsValidSlug(string? slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return false;
            }

            var trimmed = slug.Trim();
            return SlugRegex.IsMatch(trimmed);
        }
    }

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


