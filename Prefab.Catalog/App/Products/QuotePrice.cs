using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Prefab.Base.Catalog.Products;
using Prefab.Catalog.Data;
using Prefab.Catalog.Domain.Entities;
using Prefab.Catalog.Domain.Exceptions;
using Prefab.Catalog.Domain.Services;
using Prefab.Endpoints;
using Prefab.Handler;
using Prefab.Module;
using Prefab.Shared.Catalog.Products;
using SharedQuotePrice = Prefab.Shared.Catalog.Products.QuotePrice;

namespace Prefab.Catalog.App.Products;

public class QuotePrice : SharedQuotePrice
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost(
                    "/api/catalog/price-quotes",
                    async (IPriceQuoteClient client, Request request, CancellationToken cancellationToken) =>
                    {
                        var response = await client.Quote(request, cancellationToken);
                        return Results.Ok(response);
                    })
                .WithModuleName<IModule>(nameof(QuotePrice))
                .WithTags("Products");
        }
    }

    internal sealed class Handler(
        ICatalogDbContextFactory dbFactory,
        RuleEvaluator ruleEvaluator,
        VariantResolver variantResolver,
        IPricingService pricingService) : IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            var trimmedSku = string.IsNullOrWhiteSpace(request.Sku) ? null : request.Sku.Trim();

            await using var db = await dbFactory.CreateReadOnlyAsync(cancellationToken);

            var (model, initialVariant) = await LoadProductContextAsync(db, request, trimmedSku, cancellationToken);

            var optionSelections = (request.Selections ?? Array.Empty<Selection>())
                .Select(selection => new OptionSelection(selection.OptionDefinitionId, selection.OptionValueId, selection.NumericValue))
                .ToList();

            var evaluation = ruleEvaluator.Evaluate(model, optionSelections);
            if (!evaluation.IsValid)
            {
                throw new DomainValidationException(string.Join("; ", evaluation.Errors));
            }

            var variantResult = variantResolver.Resolve(model, evaluation.Selections, trimmedSku);
            if (!variantResult.IsSuccess)
            {
                throw new DomainValidationException(string.Join("; ", variantResult.Errors));
            }

            var resolvedVariant = variantResult.Variant ?? initialVariant;

            var sanitizedSelections = evaluation.Selections
                .Select(selection => new Selection(selection.OptionDefinitionId, selection.OptionValueId, selection.NumericValue))
                .ToList();

            var pricingRequest = new Request(
                resolvedVariant?.Id ?? request.ProductId ?? model.Id,
                resolvedVariant?.Sku ?? trimmedSku,
                sanitizedSelections);

            return await pricingService.QuoteAsync(pricingRequest, cancellationToken);
        }

        private static async Task<(Product Model, Product? Variant)> LoadProductContextAsync(
            IModuleDbReadOnly db,
            Request request,
            string? trimmedSku,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(trimmedSku))
            {
                var variantInfo = await db.Products
                    .Where(product => product.DeletedOn == null && product.Sku != null && product.Sku == trimmedSku)
                    .Select(product => new { product.Id, product.Kind, product.ParentProductId })
                    .FirstOrDefaultAsync(cancellationToken);

                if (variantInfo is null)
                {
                    throw new CatalogNotFoundException("Product", trimmedSku);
                }

                if (variantInfo.Kind == ProductKind.Model)
                {
                    var modelForSku = await LoadModelAsync(db, variantInfo.Id, cancellationToken);
                    return (modelForSku, null);
                }

                if (variantInfo.ParentProductId is null)
                {
                    throw new CatalogNotFoundException("Product", trimmedSku);
                }

                var model = await LoadModelAsync(db, variantInfo.ParentProductId.Value, cancellationToken);
                var variant = model.Variants.FirstOrDefault(product => product.Id == variantInfo.Id && product.DeletedOn == null)
                    ?? throw new CatalogNotFoundException("Product", trimmedSku);

                return (model, variant);
            }

            if (request.ProductId.HasValue)
            {
                var identifier = request.ProductId.Value;
                var productInfo = await db.Products
                    .Where(product => product.DeletedOn == null && product.Id == identifier)
                    .Select(product => new { product.Id, product.Kind, product.ParentProductId })
                    .FirstOrDefaultAsync(cancellationToken);

                if (productInfo is null)
                {
                    throw new CatalogNotFoundException("Product", identifier.ToString());
                }

                if (productInfo.Kind == ProductKind.Model)
                {
                    var model = await LoadModelAsync(db, productInfo.Id, cancellationToken);
                    return (model, null);
                }

                if (productInfo.ParentProductId is null)
                {
                    throw new CatalogNotFoundException("Product", identifier.ToString());
                }

                var parentModel = await LoadModelAsync(db, productInfo.ParentProductId.Value, cancellationToken);
                var variant = parentModel.Variants.FirstOrDefault(product => product.Id == productInfo.Id && product.DeletedOn == null)
                    ?? throw new CatalogNotFoundException("Product", identifier.ToString());

                return (parentModel, variant);
            }

            throw new DomainValidationException("Either productId or sku must be provided.");
        }

        private static async Task<Product> LoadModelAsync(IModuleDbReadOnly db, Guid modelId, CancellationToken cancellationToken)
        {
            var model = await db.Products
                .Where(product => product.DeletedOn == null && product.Id == modelId && product.Kind == ProductKind.Model)
                .Include(product => product.Options).ThenInclude(option => option.Values)
                .Include(product => product.Options).ThenInclude(option => option.Tiers)
                .Include(product => product.RuleSets).ThenInclude(rule => rule.Conditions)
                .Include(product => product.Variants).ThenInclude(variant => variant.AxisValues)
                .Include(product => product.AxisValues)
                .FirstOrDefaultAsync(cancellationToken);

            if (model is null)
            {
                throw new CatalogNotFoundException("Product", modelId.ToString());
            }

            return model;
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request)
                .Must(HasLookupKey)
                .WithMessage("Either productId or sku must be provided.");

            RuleFor(request => request.Sku)
                .Cascade(CascadeMode.Stop)
                .Must(sku => string.IsNullOrWhiteSpace(sku) || sku.Trim().Length > 0)
                .WithMessage("Sku cannot be empty.")
                .MaximumLength(ProductRules.SkuMaxLength)
                .When(request => !string.IsNullOrWhiteSpace(request.Sku));

            RuleFor(request => request.Selections)
                .NotNull().WithMessage("Selections cannot be null.");

            RuleForEach(request => request.Selections)
                .SetValidator(new SelectionValidator());
        }

        private static bool HasLookupKey(Request request) =>
            request.ProductId.HasValue || !string.IsNullOrWhiteSpace(request.Sku);

        private sealed class SelectionValidator : AbstractValidator<Selection>
        {
            public SelectionValidator()
            {
                RuleFor(selection => selection.OptionDefinitionId)
                    .NotEmpty().WithMessage("OptionDefinitionId is required.");

                RuleFor(selection => selection)
                    .Must(selection => selection.OptionValueId.HasValue || selection.NumericValue.HasValue)
                    .WithMessage("Each selection must include optionValueId or numericValue.");
            }
        }
    }
}
