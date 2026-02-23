using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Prefab.Tests.Infrastructure;
using Shouldly;

namespace Prefab.Tests.Integration.Modules.Catalog.App.Products;

[Trait(TraitName.Category, TraitCategory.Integration)]
public sealed class CatalogProductDetailShould(PrefabCompositeFixture_Ephemeral fixture)
    : IClassFixture<PrefabCompositeFixture_Ephemeral>
{
    [Fact]
    public async Task ReturnNotFoundProblemDetailsForUnknownSlug()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = fixture.CreateHttpClientForWeb();
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Forwarded-Proto", "https");

        var response = await client.GetAsync("/api/catalog/products/does-not-exist", cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails?>(cancellationToken: cancellationToken);
        problem.ShouldNotBeNull();
        problem!.Title.ShouldBe("Resource not found.");
        problem.Type.ShouldBe("https://prefab.dev/problems/not-found");
    }
}

