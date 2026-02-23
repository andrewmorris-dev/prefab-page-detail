using Bunit;
using Shouldly;

namespace Prefab.Tests.Web.Client;

[Trait(TraitName.Category, TraitCategory.Unit)]
public sealed class BunitSmokeTests : BunitContext
{
    [Fact]
    public void RenderSimpleMarkup()
    {
        var cut = Render(builder =>
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "bunit-smoke");
            builder.CloseElement();
        });

        cut.Find(".bunit-smoke").ShouldNotBeNull();
    }
}
