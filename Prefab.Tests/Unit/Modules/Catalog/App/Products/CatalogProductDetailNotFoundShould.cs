using System.Text.Json;
using Prefab.Tests.Infrastructure;
using Shouldly;

namespace Prefab.Tests.Unit.Modules.Catalog.App.Products;

[Collection("Prefab.Debug")]
[Trait(TraitName.Category, TraitCategory.Integration)]
public sealed class CatalogProductDetailNotFoundShould(PrefabCompositeFixture_Debug fixture)
{
    [Fact]
    public async Task ReturnNotFoundProblemDetailsForUnknownSlug()
    {
        var client = fixture.CreateHttpClientForWeb();

        using var response = await client.GetAsync("/api/catalog/products/does-not-exist", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var payload = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(payload);
        json.RootElement.GetProperty("title").GetString().ShouldNotBeNull().ToLowerInvariant().ShouldContain("not found");
    }
}
