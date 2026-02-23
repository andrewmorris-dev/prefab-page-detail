using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Prefab.Tests.Infrastructure;
using Shouldly;

namespace Prefab.Tests.Integration.Modules.Catalog.App.Categories;

[Trait(TraitName.Category, TraitCategory.Integration)]
public sealed class CategoriesCreateShould(PrefabCompositeFixture_Ephemeral fixture)
    : IClassFixture<PrefabCompositeFixture_Ephemeral>
{
    [Fact]
    public async Task ReturnDomainProblemDetailsWhenNameAlreadyExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = fixture.CreateHttpClientForWeb();
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Forwarded-Proto", "https");

        var suffix = Guid.NewGuid().ToString("N")[..6];
        var name = $"Duplicate Category {suffix}";
        var description = $"Duplicate description {suffix}";

        var payload = new { name, description };

        var firstResponse = await client.PostAsJsonAsync("/api/catalog/categories", payload, cancellationToken);
        firstResponse.EnsureSuccessStatusCode();

        var secondResponse = await client.PostAsJsonAsync("/api/catalog/categories", payload, cancellationToken);

        var responseBody = await secondResponse.Content.ReadAsStringAsync(cancellationToken);
        secondResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest, responseBody);

        var problem = JsonSerializer.Deserialize<ProblemDetails?>(responseBody, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        problem.ShouldNotBeNull();
        problem!.Type.ShouldBe("https://prefab.dev/problems/domain-error");
        problem.Title.ShouldBe("Request could not be processed.");
        problem.Detail.ShouldNotBeNull();
        problem.Detail!.ShouldContain(name);
    }
}



