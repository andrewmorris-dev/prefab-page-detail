using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Prefab.Web.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

builder.Services.AddTelerikBlazor();
builder.Services.AddSingleton<INotificationService, NotificationService>();

builder.Services.AddScoped<ICategoriesPageService, CategoriesPageService>();
builder.Services.AddScoped<INavMenuService, NavMenuService>();
builder.Services.AddScoped<IProductListingService, ProductListingService>();
builder.Services.AddScoped<IHomePageService, HomePageService>();
builder.Services.AddScoped<IProductDisplayService, ProductDisplayService>();

await builder.Build().RunAsync();
