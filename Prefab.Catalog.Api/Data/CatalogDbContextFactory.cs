using Microsoft.EntityFrameworkCore;
using Prefab.Catalog.Data;

namespace Prefab.Catalog.Api.Data;

internal sealed class CatalogDbContextFactory(
    IDbContextFactory<AppDb> writeFactory,
    IDbContextFactory<AppDbReadOnly> readFactory) : ICatalogDbContextFactory
{
    public async ValueTask<IModuleDb> CreateWritableAsync(CancellationToken cancellationToken = default) =>
        await writeFactory.CreateDbContextAsync(cancellationToken);

    public async ValueTask<IModuleDbReadOnly> CreateReadOnlyAsync(CancellationToken cancellationToken = default) =>
        await readFactory.CreateDbContextAsync(cancellationToken);
}

