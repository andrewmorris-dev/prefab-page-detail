namespace Prefab.Shared.Catalog.Categories;

public abstract class GetCategories
{
    public record Response(IReadOnlyList<ListItem> Categories);
    
    public record ListItem(Guid Id, string Name, string ParentName);
}