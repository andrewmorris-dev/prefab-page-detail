namespace Prefab.Shared.Catalog.Categories;

public class CreateCategory
{
    public record Request(
        string Name, 
        string Description);

    public record Response(
        Guid Id);
}
