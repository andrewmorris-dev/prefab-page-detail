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
using SharedProductDetail = Prefab.Shared.Catalog.Products.GetProductDetail;

namespace Prefab.Catalog.App.Products;

/// <summary>
/// Exposes the PDP configuration endpoint that surfaces model details, options, specs, and metadata for a given product slug.
/// </summary>
public class GetProductDetail : SharedProductDetail
{
    private static readonly Regex SlugRegex = new(ProductRules.SlugPattern, RegexOptions.Compiled);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(
                    "/api/catalog/products/{slug}",
                    async (IProductClient productClient, string slug, CancellationToken cancellationToken) =>
                    {
                        try
                        {
                            var response = await productClient.GetProductDetail(slug, cancellationToken);
                            return Results.Ok(response);
                        }
                        catch (CatalogNotFoundException ex)
                        {
                            return Results.NotFound(ApiProblemDetails.NotFound(ex.Resource, ex.Identifier, ex.Message));
                        }
                    })
                .WithModuleName<IModule>(nameof(GetProductDetail))
                .WithTags("Products");
        }
    }

    /// <summary>
    /// Handler responsible for loading the requested product model and projecting it into the shared DTO that powers the PDP.
    /// </summary>
    internal sealed class Handler(ICatalogDbContextFactory dbFactory, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<string, Response>
    {
        public async Task<Response> Execute(string slug, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slug);

            var normalizedSlug = slug.Trim();

            await using var db = await dbFactory.CreateReadOnlyAsync(cancellationToken);

            var product = await db.Products
                .Where(model => model.DeletedOn == null && model.Kind == ProductKind.Model && model.Slug == normalizedSlug)
                .Include(model => model.Variants).ThenInclude(variant => variant.AxisValues)
                .Include(model => model.Options).ThenInclude(option => option.Values)
                .Include(model => model.Options).ThenInclude(option => option.Tiers)
                .Include(model => model.RuleSets).ThenInclude(rule => rule.Conditions)
                .Include(model => model.Attributes).ThenInclude(attribute => attribute.AttributeDefinition)
                .Include(model => model.Categories).ThenInclude(category => category.Category)
                .FirstOrDefaultAsync(cancellationToken);

            if (product is null)
            {
                throw new CatalogNotFoundException("Product", normalizedSlug);
            }

            var optionDtos = MapOptions(product);
            var specDtos = MapSpecs(product);
            var genericAttributes = await LoadGenericAttributesAsync(db, product.Id, cancellationToken);

            var categoryDtos = product.Categories
                .Where(pc => pc.Category is not null)
                .Select(pc => new SharedProductDetail.CategoryDto(
                    pc.Category.Id,
                    pc.Category.Name,
                    pc.Category!.Slug ?? string.Empty))
                .ToList();

            var payload = new SharedProductDetail.ProductDetailDto(
                product.Id,
                product.Name,
                product.Slug ?? normalizedSlug,
                product.Description,
                product.Price,
                product.Sku,
                categoryDtos,
                optionDtos,
                specDtos,
                genericAttributes);

            return new Response(payload);
        }

        private static IReadOnlyList<SharedProductDetail.OptionDefinitionDto> MapOptions(Product product)
        {
            var activeOptions = product.Options
                .Where(option => option.DeletedOn == null)
                .OrderBy(option => option.Name)
                .ToList();

            var optionLookup = activeOptions.ToDictionary(option => option.Id);
            var valueLookup = activeOptions
                .SelectMany(option => option.Values.Where(value => value.DeletedOn == null))
                .ToDictionary(value => value.Id);

            var (definitionRules, valueRules) = MapRuleSets(product, optionLookup, valueLookup);

            var optionDtos = new List<SharedProductDetail.OptionDefinitionDto>(activeOptions.Count);
            foreach (var option in activeOptions)
            {
                var tiers = option.Tiers
                    .Where(tier => tier.DeletedOn == null)
                    .OrderBy(tier => tier.FromInclusive)
                    .Select(tier => new SharedProductDetail.OptionTierDto(tier.FromInclusive, tier.ToInclusive, tier.UnitRate, tier.FlatDelta))
                    .ToList();

                var valueDtos = option.Values
                    .Where(value => value.DeletedOn == null)
                    .OrderBy(value => value.Label)
                    .Select(value => new SharedProductDetail.OptionValueDto(
                        value.Id,
                        value.Code,
                        value.Label,
                        value.PriceDelta,
                        (int)value.PriceDeltaKind,
                        TryGetRules(valueRules, value.Id)))
                    .ToList();

                optionDtos.Add(new SharedProductDetail.OptionDefinitionDto(
                    option.Id,
                    option.Code,
                    option.Name,
                    (int)option.DataType,
                    option.IsVariantAxis,
                    option.Unit,
                    option.Min,
                    option.Max,
                    option.Step,
                    option.PricePerUnit,
                    tiers,
                    valueDtos,
                    TryGetRules(definitionRules, option.Id)));
            }

            return optionDtos;
        }

        private static (Dictionary<Guid, List<SharedProductDetail.RuleSetDto>> DefinitionRules, Dictionary<Guid, List<SharedProductDetail.RuleSetDto>> ValueRules) MapRuleSets(
            Product product,
            IReadOnlyDictionary<Guid, OptionDefinition> optionLookup,
            IReadOnlyDictionary<Guid, OptionValue> valueLookup)
        {
            var definitionRules = new Dictionary<Guid, List<SharedProductDetail.RuleSetDto>>();
            var valueRules = new Dictionary<Guid, List<SharedProductDetail.RuleSetDto>>();

            foreach (var ruleSet in product.RuleSets.Where(rule => rule.DeletedOn == null))
            {
                var conditions = new List<SharedProductDetail.ConditionDto>();

                foreach (var condition in ruleSet.Conditions.Where(condition => condition.DeletedOn == null))
                {
                    if (!optionLookup.TryGetValue(condition.LeftOptionDefinitionId, out var leftOption))
                    {
                        continue;
                    }

                    string? rightValueCode = null;
                    if (condition.RightOptionValueId.HasValue && valueLookup.TryGetValue(condition.RightOptionValueId.Value, out var rightValue))
                    {
                        rightValueCode = rightValue.Code;
                    }

                    conditions.Add(new SharedProductDetail.ConditionDto(
                        leftOption.Code,
                        condition.Operator.ToString(),
                        rightValueCode,
                        condition.RightList,
                        condition.RightNumber,
                        condition.RightMin,
                        condition.RightMax));
                }

                if (conditions.Count == 0)
                {
                    continue;
                }

                var dto = new SharedProductDetail.RuleSetDto(
                    ruleSet.Effect.ToString(),
                    ruleSet.Mode.ToString(),
                    conditions);

                var target = ruleSet.TargetKind == OptionRuleTargetKind.OptionDefinition
                    ? definitionRules
                    : valueRules;

                if (!target.TryGetValue(ruleSet.TargetId, out var bucket))
                {
                    bucket = new List<SharedProductDetail.RuleSetDto>();
                    target[ruleSet.TargetId] = bucket;
                }

                bucket.Add(dto);
            }

            return (definitionRules, valueRules);
        }

        private static IReadOnlyList<SharedProductDetail.RuleSetDto>? TryGetRules(
            IReadOnlyDictionary<Guid, List<SharedProductDetail.RuleSetDto>> source,
            Guid targetId) =>
            source.TryGetValue(targetId, out var rules) ? rules : null;

        private static IReadOnlyList<SharedProductDetail.SpecDto> MapSpecs(Product product) =>
            product.Attributes
                .Where(attribute => attribute.DeletedOn == null && attribute.AttributeDefinition.DeletedOn == null)
                .Select(attribute => new SharedProductDetail.SpecDto(
                    attribute.AttributeDefinition.Name,
                    attribute.Value,
                    attribute.NumericValue,
                    attribute.UnitCode))
                .ToList();

        private static async Task<IReadOnlyDictionary<string, string>?> LoadGenericAttributesAsync(
            IModuleDbReadOnly db,
            Guid productId,
            CancellationToken cancellationToken)
        {
            var attributes = await db.GenericAttributes
                .Where(attribute =>
                    attribute.DeletedOn == null &&
                    attribute.EntityId == productId &&
                    attribute.KeyGroup == typeof(Product).FullName)
                .Select(attribute => new { attribute.Key, attribute.Value })
                .ToDictionaryAsync(attribute => attribute.Key, attribute => attribute.Value, cancellationToken);

            return attributes.Count == 0 ? null : attributes;
        }
    }

    internal sealed class Validator : AbstractValidator<string>
    {
        public Validator()
        {
            RuleFor(slug => slug)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Slug is required.")
                .Must(slug => !string.IsNullOrWhiteSpace(slug?.Trim()))
                .WithMessage("Slug is required.")
                .Must(slug => slug is null || slug.Trim().Length <= ProductRules.SlugMaxLength)
                .WithMessage($"Slug cannot exceed {ProductRules.SlugMaxLength} characters.")
                .Must(IsValidSlug)
                .WithMessage("Slug must use lowercase letters, numbers, and hyphens.");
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
}
