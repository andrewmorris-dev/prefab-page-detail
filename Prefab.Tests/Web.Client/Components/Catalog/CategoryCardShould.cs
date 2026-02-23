using Bunit;
using Microsoft.AspNetCore.Components;
using Prefab.Web.Client.Components.Catalog;
using Prefab.Web.Client.ViewModels.Catalog;
using Shouldly;

namespace Prefab.Tests.Web.Client.Components.Catalog;

[Trait(TraitName.Category, TraitCategory.Unit)]
public sealed class CategoryCardShould : BunitContext
{
    [Fact]
    public void RenderImageAndTitle()
    {
        var model = new CategoryCardModel
        {
            Title = "Ceiling Supports",
            Url = "/catalog/products?category-slug=ceiling-supports",
            ImageUrl = "/images/categories/ceiling-supports.png",
            SecondaryText = "2 products"
        };

        var cut = Render<CategoryCard>(parameters => parameters.Add(p => p.Category, model));

        var root = cut.Find($".{TemplateCss.CardRoot}");
        root.ClassList.ShouldContain(TemplateCss.CategoryCardRoot);

        var image = cut.Find($".{TemplateCss.CategoryCardImage} img");
        image.GetAttribute("src").ShouldBe(model.ImageUrl);
        image.GetAttribute("alt").ShouldBe(model.Title);

        var title = cut.Find($".{TemplateCss.CategoryCardName}");
        title.TextContent.Trim().ShouldBe(model.Title);

        var secondary = cut.Find($".{TemplateCss.CategoryCardProducts}");
        secondary.TextContent.Trim().ShouldBe("2 products");
    }

    [Fact]
    public void RenderPlaceholderWhenNoImage()
    {
        const string placeholder = "No image available";
        var model = new CategoryCardModel
        {
            Title = "Prefabricated Assemblies",
            Url = "/catalog/products?category-slug=prefab-assemblies"
        };

        var cut = Render<CategoryCard>(parameters =>
        {
            parameters.Add(p => p.Category, model);
            parameters.Add(p => p.ImagePlaceholderText, placeholder);
        });

        var placeholderNode = cut.Find($".{TemplateCss.CategoryCardImage} .{TemplateCss.CategoryCardImagePlaceholder}");
        placeholderNode.TextContent.Trim().ShouldBe(placeholder);
    }

    [Fact]
    public void InvokeSelectionCallback()
    {
        var model = new CategoryCardModel
        {
            Title = "Rod & Strut Hardware",
            Url = "/catalog/products?category-slug=rod-strut-hardware"
        };

        CategoryCardModel? selected = null;

        var cut = Render<CategoryCard>(parameters =>
        {
            parameters.Add(p => p.Category, model);
            parameters.Add(p => p.OnCategorySelected, EventCallback.Factory.Create<CategoryCardModel>(this, value => selected = value));
        });

        cut.Find("a").Click();

        selected.ShouldNotBeNull();
        ReferenceEquals(selected, model).ShouldBeTrue();
    }
}
