using Prefab.Catalog.Domain.Entities;
using Prefab.Catalog.Domain.Services;
using Shouldly;

namespace Prefab.Tests.Unit.Modules.Catalog.Domain.Services;

[Trait(TraitName.Category, TraitCategory.Unit)]
public sealed class RuleEvaluatorShould
{
    private readonly StubUniqueChecker _checker = new();

    [Fact]
    public async Task HideOptionsWhenShowRuleNotSatisfied()
    {
        var (model, lengthOption, colorOption, redValue) = await BuildModelAsync();

        var showRule = OptionRuleSet.Create(model, OptionRuleTargetKind.OptionDefinition, colorOption.Id, RuleEffect.Show, RuleMode.All);
        showRule.AddCondition(lengthOption, RuleOperator.GreaterThanOrEqual, rightNumber: 10m);

        var evaluator = new RuleEvaluator();
        var selections = new[]
        {
            new OptionSelection(lengthOption.Id, null, 5m),
            new OptionSelection(colorOption.Id, redValue.Id, null)
        };

        var result = evaluator.Evaluate(model, selections);

        result.IsValid.ShouldBeTrue();
        result.Selections.ShouldContain(s => s.OptionDefinitionId == lengthOption.Id);
        result.Selections.ShouldNotContain(s => s.OptionDefinitionId == colorOption.Id);
    }

    [Fact]
    public async Task RejectSelectionsForDisabledOptions()
    {
        var (model, lengthOption, colorOption, redValue) = await BuildModelAsync();

        var enableRule = OptionRuleSet.Create(model, OptionRuleTargetKind.OptionDefinition, colorOption.Id, RuleEffect.Enable, RuleMode.All);
        enableRule.AddCondition(lengthOption, RuleOperator.GreaterThanOrEqual, rightNumber: 10m);

        var evaluator = new RuleEvaluator();
        var selections = new[]
        {
            new OptionSelection(lengthOption.Id, null, 5m),
            new OptionSelection(colorOption.Id, redValue.Id, null)
        };

        var result = evaluator.Evaluate(model, selections);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("disabled", StringComparison.OrdinalIgnoreCase));
        result.Selections.ShouldContain(s => s.OptionDefinitionId == lengthOption.Id);
        result.Selections.ShouldNotContain(s => s.OptionDefinitionId == colorOption.Id);
    }

    [Fact]
    public async Task EnsureRequiredOptionsAreSelected()
    {
        var (model, lengthOption, colorOption, redValue) = await BuildModelAsync();

        var requireRule = OptionRuleSet.Create(model, OptionRuleTargetKind.OptionDefinition, colorOption.Id, RuleEffect.Require, RuleMode.All);
        requireRule.AddCondition(lengthOption, RuleOperator.GreaterThanOrEqual, rightNumber: 10m);

        var evaluator = new RuleEvaluator();
        var selections = new[]
        {
            new OptionSelection(lengthOption.Id, null, 15m)
        };

        var result = evaluator.Evaluate(model, selections);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task HonourValueLevelRequirements()
    {
        var (model, lengthOption, colorOption, redValue) = await BuildModelAsync();
        var blueValue = colorOption.AddValue("blue", "Blue", 0m, PriceDeltaKind.Absolute);

        var requireRule = OptionRuleSet.Create(model, OptionRuleTargetKind.OptionValue, redValue.Id, RuleEffect.Require, RuleMode.All);
        requireRule.AddCondition(lengthOption, RuleOperator.GreaterThanOrEqual, rightNumber: 10m);

        var evaluator = new RuleEvaluator();
        var selections = new[]
        {
            new OptionSelection(lengthOption.Id, null, 12m),
            new OptionSelection(colorOption.Id, blueValue.Id, null)
        };

        var result = evaluator.Evaluate(model, selections);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.Contains("requires a different value", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task HideColorWhenOctagonAndRequireDropwireForAdjustable()
    {
        var checker = new StubUniqueChecker();
        var cancellationToken = TestContext.Current.CancellationToken;
        var model = await Product.CreateModel(
            $"rule-hide-{Guid.NewGuid():N}",
            $"rule-hide-{Guid.NewGuid():N}",
            description: null,
            checker,
            cancellationToken: cancellationToken);
        model.SetBasePrice(10m);

        var boxShape = await OptionDefinition.CreateChoice(model, "box_shape", "Box Shape", checker, cancellationToken: cancellationToken);
        var octagon = boxShape.AddValue("octagon", "Octagon", 0m, PriceDeltaKind.Absolute);
        var square = boxShape.AddValue("square", "Square", 0m, PriceDeltaKind.Absolute);

        var boxColor = await OptionDefinition.CreateChoice(model, "box_color", "Box Color", checker, cancellationToken: cancellationToken);
        var red = boxColor.AddValue("red", "Red", 0m, PriceDeltaKind.Absolute);

        var bracketType = await OptionDefinition.CreateChoice(model, "bracket_type", "Bracket Type", checker, cancellationToken: cancellationToken);
        var adjustable = bracketType.AddValue("adjustable", "Adjustable", 0m, PriceDeltaKind.Absolute);

        var dedicatedDropwire = await OptionDefinition.CreateChoice(model, "dedicated_dropwire", "Dedicated Dropwire", checker, cancellationToken: cancellationToken);
        dedicatedDropwire.AddValue("no", "No", 0m, PriceDeltaKind.Absolute);
        dedicatedDropwire.AddValue("yes", "Yes", 0m, PriceDeltaKind.Absolute);

        var showRule = OptionRuleSet.Create(model, OptionRuleTargetKind.OptionDefinition, boxColor.Id, RuleEffect.Show, RuleMode.All);
        showRule.AddCondition(boxShape, RuleOperator.Equal, rightOptionValueId: square.Id);

        var requireRule = OptionRuleSet.Create(model, OptionRuleTargetKind.OptionDefinition, dedicatedDropwire.Id, RuleEffect.Require, RuleMode.All);
        requireRule.AddCondition(bracketType, RuleOperator.Equal, rightOptionValueId: adjustable.Id);

        var evaluator = new RuleEvaluator();
        var selections = new[]
        {
            new OptionSelection(boxShape.Id, octagon.Id, null),
            new OptionSelection(boxColor.Id, red.Id, null),
            new OptionSelection(bracketType.Id, adjustable.Id, null)
        };

        var result = evaluator.Evaluate(model, selections);

        result.IsValid.ShouldBeFalse();
        result.Selections.ShouldContain(s => s.OptionDefinitionId == boxShape.Id);
        result.Selections.ShouldNotContain(s => s.OptionDefinitionId == boxColor.Id);
        result.Errors.ShouldContain(e => e.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    private async Task<(Product Model, OptionDefinition Length, OptionDefinition Color, OptionValue Red)> BuildModelAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var model = await Product.CreateModel(
            $"rule-model-{Guid.NewGuid():N}",
            $"rule-model-{Guid.NewGuid():N}",
            description: null,
            _checker,
            cancellationToken: cancellationToken);
        model.SetBasePrice(10m);

        var lengthOption = await OptionDefinition.CreateNumber(
            model,
            "length",
            "Length",
            "ft",
            0m,
            100m,
            1m,
            0.5m,
            _checker,
            cancellationToken: cancellationToken);

        var colorOption = await OptionDefinition.CreateChoice(model, "color", "Color", _checker, cancellationToken: cancellationToken);
        var redValue = colorOption.AddValue("red", "Red", 0m, PriceDeltaKind.Absolute);

        return (model, lengthOption, colorOption, redValue);
    }

    private sealed class StubUniqueChecker : IUniqueChecker
    {
        public Task<bool> CategoryNameIsUnique(string name, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<bool> ProductModelNameIsUnique(string name, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<bool> ProductSlugIsUnique(string? slug, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<bool> ProductSkuIsUnique(string sku, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<bool> OptionCodeIsUniqueForProduct(Guid productId, string code, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
