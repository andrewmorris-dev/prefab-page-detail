namespace Prefab.Shared.Catalog.Products;

public abstract class QuotePrice
{
    public sealed record Request(
        Guid? ProductId,
        string? Sku,
        IReadOnlyList<Selection> Selections)
    {
        public IReadOnlyList<Selection> Selections { get; init; } = Selections ?? Array.Empty<Selection>();
    }

    public sealed record Selection(
        Guid OptionDefinitionId,
        Guid? OptionValueId,
        decimal? NumericValue);

    public sealed record Response(
        decimal UnitPrice,
        IReadOnlyList<QuoteBreakdown> Breakdown);

    public sealed record QuoteBreakdown(
        string Option,
        string Chosen,
        decimal Delta);
}
