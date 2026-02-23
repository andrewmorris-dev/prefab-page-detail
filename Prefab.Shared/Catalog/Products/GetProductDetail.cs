namespace Prefab.Shared.Catalog.Products;

public abstract class GetProductDetail
{
    public enum OptionDataType
    {
        Choice = 0,
        Number = 1
    }

    public enum PriceDeltaKind
    {
        Absolute = 0,
        Percent = 1
    }

    public sealed record Response(ProductDetailDto Product);

    public sealed record ProductDetailDto(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        decimal? Price,
        string? Sku,
        IReadOnlyList<CategoryDto> Categories,
        IReadOnlyList<OptionDefinitionDto> Options,
        IReadOnlyList<SpecDto> Specs,
        IReadOnlyDictionary<string, string>? GenericAttributes);

    public sealed record OptionDefinitionDto(
        Guid Id,
        string Code,
        string Name,
        int DataType,
        bool IsVariantAxis,
        string? Unit,
        decimal? Min,
        decimal? Max,
        decimal? Step,
        decimal? PricePerUnit,
        IReadOnlyList<OptionTierDto> Tiers,
        IReadOnlyList<OptionValueDto> Values,
        IReadOnlyList<RuleSetDto>? Rules);

    public sealed record OptionValueDto(
        Guid Id,
        string Code,
        string Label,
        decimal? PriceDelta,
        int PriceDeltaKind,
        IReadOnlyList<RuleSetDto>? Rules);

    public sealed record OptionTierDto(
        decimal FromInclusive,
        decimal? ToInclusive,
        decimal UnitRate,
        decimal? FlatDelta);

    public sealed record RuleSetDto(
        string Effect,
        string Mode,
        IReadOnlyList<ConditionDto> Conditions);

    public sealed record ConditionDto(
        string LeftOptionCode,
        string Operator,
        string? RightValueCode,
        string? RightList,
        decimal? RightNumber,
        decimal? RightMin,
        decimal? RightMax);

    public sealed record SpecDto(
        string Name,
        string? Value,
        decimal? NumericValue,
        string? UnitCode);

    public sealed record CategoryDto(
        Guid Id,
        string Name,
        string Slug);
}
