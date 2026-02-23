using System.Reflection;
using FluentValidation;
using Prefab.Catalog.App.Products;
using Prefab.Handler;
using Prefab.Handler.Decorators;
using Shouldly;

namespace Prefab.Tests.Unit.Modules.Catalog.App.Products;

public sealed class QuotePriceShould
{
    [Fact]
    public async Task RejectRequestsWithoutLookupIdentifiers()
    {
        var services = new ServiceCollection();
        services.AddScoped<IValidator<QuotePrice.Request>>(_ => CreateValidator());
        services.AddScoped<IHandler<QuotePrice.Request, QuotePrice.Response>, StubHandler>();
        services.AddSingleton<IHandlerDecorator, ValidationDecorator>();

        using var provider = services.BuildServiceProvider();
        var invoker = new HandlerInvoker(provider.GetServices<IHandlerDecorator>(), provider);

        var request = new QuotePrice.Request(null, null, Array.Empty<QuotePrice.Selection>());

        var act = () => invoker.Execute<QuotePrice.Request, QuotePrice.Response>(request, TestContext.Current.CancellationToken);

        var exception = await act.ShouldThrowAsync<ValidationException>();
        exception.Errors.ShouldContain(failure => failure.ErrorMessage == "Either productId or sku must be provided.");
    }

    private sealed class StubHandler : IHandler<QuotePrice.Request, QuotePrice.Response>
    {
        public Task<QuotePrice.Response> Execute(QuotePrice.Request request, CancellationToken cancellationToken)
            => Task.FromResult(new QuotePrice.Response(0m, Array.Empty<QuotePrice.QuoteBreakdown>()));
    }

    private static IValidator<QuotePrice.Request> CreateValidator()
    {
        var validatorType = typeof(QuotePrice).GetNestedType("Validator", BindingFlags.NonPublic | BindingFlags.Instance);
        validatorType.ShouldNotBeNull();

        return (IValidator<QuotePrice.Request>)Activator.CreateInstance(validatorType!)!;
    }
}
